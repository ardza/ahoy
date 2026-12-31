using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;

namespace Ahoy
{
    /// <summary>
    /// Reads keyboard, mouse and any gamepad straight from the Input System and fills <see cref="Controls"/>.
    /// Also drives rumble and the DualSense lightbar, and looks after the mouse cursor.
    /// Controls.Look is degrees to turn this frame, x right and y up, whichever device it came from.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class InputReader : MonoBehaviour
    {
        public static InputReader Instance { get; private set; }

        /// Space or Cross is down now. Lets a held jump go higher and climbs without a second press.
        public static bool JumpHeld { get; private set; }
        /// Throw is down now: keeps loading at the raft's side.
        public static bool ThrowHeld { get; private set; }
        /// Set by the aim code: slows the stick as the raft passes under the marker. 1 = normal.
        public static float LookFriction = 1f;
        /// Swaps to the experimental first-person view.
        public static bool DebugViewDown { get; private set; }

        const float MouseDegrees = 0.075f, StickYaw = 210f, StickPitch = 135f;

        readonly DeviceArbiter _arbiter = new DeviceArbiter();
        Gamepad _pad;
        bool _sprintToggle, _focused = true;
        int _skipMouse;
        float _stickRamp;

        void Awake()
        {
            Instance = this;
            Controls.Glyph = Glyph;
            Controls.Rumble = AddRumble;
            Controls.Lightbar = SetLightbar;
            _arbiter.Reset(Gamepad.current != null && Mouse.current == null);
            Controls.UsingGamepad = _arbiter.Gamepad;
        }

        void OnEnable()
        {
            InputSystem.onDeviceChange += OnDeviceChange;
            Run.Restarting += OnRestart;
            Application.quitting += ReleaseHaptics;
        }

        void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            Run.Restarting -= OnRestart;
            Application.quitting -= ReleaseHaptics;
            ReleaseHaptics();
            Clear();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void OnRestart() { _sprintToggle = false; _pulses.Clear(); _callerColourUntil = 0f; LookFriction = 1f; }

        void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (!(device is Gamepad pad)) return;
            if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected || change == InputDeviceChange.Enabled) _colourDirty = true;
            if (pad == _pad && (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected))
            {
                _pad = null; _sprintToggle = false;
                _sentLow = _sentHigh = 0f; _colourDirty = true;
                if (Keyboard.current != null) { _arbiter.Reset(false); Controls.UsingGamepad = false; }
            }
        }

        void OnApplicationFocus(bool focused)
        {
            _focused = focused;
            _skipMouse = 3; // the first movement after getting the cursor back is a jump, not a look
            if (!focused) { _pulses.Clear(); ReleaseHaptics(); Clear(); _sprintToggle = false; }
            else _colourDirty = true;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Poll(dt);
            TickCursor();
            TickHaptics(dt);
        }

        // ------------------------------------------------------------------ reading

        void Poll(float dt)
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            bool padPress = PickPad(out float padStick);

            // Keyboard and mouse
            var move = Vector2.zero; var look = Vector2.zero;
            bool jump = false, jumpHeld = false, sprint = false, grab = false, grabHeld = false, drop = false, aim = false, thr = false, thrHeld = false,
                brace = false, whistle = false, pause = false, confirm = false, back = false;
            bool keyPress = false; float travel = 0f;
            DebugViewDown = false;
            Controls.EmoteHeld = kb != null && kb.tKey.isPressed || _pad != null && _pad.dpad.up.isPressed;
            Controls.CargoHeld = kb != null && kb.tabKey.isPressed || _pad != null && _pad.dpad.down.isPressed;
            Controls.BookDown = kb != null && kb.bKey.wasPressedThisFrame || _pad != null && _pad.dpad.right.wasPressedThisFrame;
            Controls.PeeDown = kb != null && kb.pKey.wasPressedThisFrame || _pad != null && _pad.dpad.left.wasPressedThisFrame;
            Controls.PeeHeld = kb != null && kb.pKey.isPressed || _pad != null && _pad.dpad.left.isPressed;
            Controls.UseDown = kb != null && kb.rKey.wasPressedThisFrame || _pad != null && _pad.buttonNorth.wasPressedThisFrame;
            Controls.UseHeld = kb != null && kb.rKey.isPressed || _pad != null && _pad.buttonNorth.isPressed;
            Controls.PointMouse = Vector2.zero; Controls.PointStick = _pad != null ? _pad.rightStick.ReadValue() : Vector2.zero;
            if (kb != null)
            {
                move.x = Axis(kb.dKey, kb.rightArrowKey) - Axis(kb.aKey, kb.leftArrowKey);
                move.y = Axis(kb.wKey, kb.upArrowKey) - Axis(kb.sKey, kb.downArrowKey);
                if (move.sqrMagnitude > 1f) move.Normalize();
                jump = kb.spaceKey.wasPressedThisFrame; jumpHeld = kb.spaceKey.isPressed;
                sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                grab = kb.eKey.wasPressedThisFrame; grabHeld = kb.eKey.isPressed;
                drop = kb.qKey.wasPressedThisFrame;
                brace = kb.leftCtrlKey.isPressed || kb.cKey.isPressed;
                whistle = kb.fKey.wasPressedThisFrame;
                pause = kb.escapeKey.wasPressedThisFrame;
                confirm = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                back = kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
                DebugViewDown = kb.f3Key.wasPressedThisFrame;
                keyPress = kb.anyKey.wasPressedThisFrame;
            }
            if (mouse != null)
            {
                var delta = mouse.delta.ReadValue();
                travel = delta.magnitude;
                aim = mouse.rightButton.isPressed;
                thr = mouse.leftButton.wasPressedThisFrame; thrHeld = mouse.leftButton.isPressed;
                keyPress |= mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
                if (_skipMouse > 0) _skipMouse--;
                else if (Cursor.lockState == CursorLockMode.Locked) Controls.PointMouse = delta;
                if (Controls.PointMouse != Vector2.zero) look += delta * (MouseDegrees * ControlSettings.MouseSensitivity);
            }

            // Gamepad
            if (_pad != null)
            {
                var stick = _pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > move.sqrMagnitude) move = Vector2.ClampMagnitude(stick * 1.05f, 1f);
                if (_pad.leftStickButton.wasPressedThisFrame) _sprintToggle = !_sprintToggle;
                if (stick.magnitude < 0.3f) _sprintToggle = false;

                look += StickLook(_pad.rightStick.ReadValue(), dt);
                jump |= _pad.buttonSouth.wasPressedThisFrame; jumpHeld |= _pad.buttonSouth.isPressed;
                sprint |= _sprintToggle;
                grab |= _pad.buttonWest.wasPressedThisFrame; grabHeld |= _pad.buttonWest.isPressed;
                drop |= _pad.buttonEast.wasPressedThisFrame;
                aim |= _pad.leftTrigger.ReadValue() > 0.25f;
                thr |= _pad.rightTrigger.wasPressedThisFrame; thrHeld |= _pad.rightTrigger.isPressed;
                brace |= _pad.leftShoulder.isPressed;
                whistle |= _pad.rightShoulder.wasPressedThisFrame;
                pause |= _pad.startButton.wasPressedThisFrame;
                confirm |= _pad.buttonSouth.wasPressedThisFrame;
                back |= _pad.buttonEast.wasPressedThisFrame;
            }
            if (ControlSettings.InvertY) look.y = -look.y;

            Controls.Move = move; Controls.Look = look;
            Controls.JumpDown = jump; JumpHeld = jumpHeld;
            Controls.SprintHeld = sprint;
            Controls.GrabDown = grab; Controls.GrabHeld = grabHeld;
            Controls.DropDown = drop;
            Controls.AimHeld = aim; Controls.ThrowDown = thr; ThrowHeld = thrHeld;
            Controls.BraceHeld = brace; Controls.WhistleDown = whistle;
            Controls.PauseDown = pause; Controls.ConfirmDown = confirm; Controls.BackDown = back;
            Controls.MenuMove = move;
            // The menu is up over a ship that goes on sinking: the captain stands there and waits.
            if (Run.MenuOpen) LetGo();

            if (_arbiter.Tick(dt, padPress, padStick, keyPress, travel))
            {
                Controls.UsingGamepad = _arbiter.Gamepad;
                _colourDirty = true;
                if (!_arbiter.Gamepad) _pulses.Clear();
            }
        }

        /// Follows whichever pad was touched last, so a second one lying on the desk can't interfere.
        bool PickPad(out float stick)
        {
            stick = 0f;
            bool press = false;
            var all = Gamepad.all;
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                bool pressed = AnyPress(p);
                float s = Mathf.Max(p.leftStick.ReadValue().magnitude, p.rightStick.ReadValue().magnitude);
                if (pressed || (s > DeviceArbiter.StickOn && (_pad == null || !Busy(_pad))))
                {
                    if (p != _pad) UsePad(p);
                }
                if (p == _pad) { press = pressed; stick = s; }
            }
            if (_pad == null && all.Count > 0) UsePad(Gamepad.current ?? all[0]);
            return press;
        }

        void UsePad(Gamepad p)
        {
            if (_pad != null && _pad.added) Silence(_pad);
            _pad = p; _sprintToggle = false;
            _sentLow = _sentHigh = 0f; _colourDirty = true;
        }

        static bool Busy(Gamepad p) =>
            p.leftStick.ReadValue().sqrMagnitude > 0.04f || p.rightStick.ReadValue().sqrMagnitude > 0.04f;

        static bool AnyPress(Gamepad p) =>
            p.buttonSouth.wasPressedThisFrame || p.buttonEast.wasPressedThisFrame || p.buttonWest.wasPressedThisFrame || p.buttonNorth.wasPressedThisFrame ||
            p.leftShoulder.wasPressedThisFrame || p.rightShoulder.wasPressedThisFrame || p.leftTrigger.wasPressedThisFrame || p.rightTrigger.wasPressedThisFrame ||
            p.startButton.wasPressedThisFrame || p.selectButton.wasPressedThisFrame || p.leftStickButton.wasPressedThisFrame || p.rightStickButton.wasPressedThisFrame ||
            p.dpad.up.wasPressedThisFrame || p.dpad.down.wasPressedThisFrame || p.dpad.left.wasPressedThisFrame || p.dpad.right.wasPressedThisFrame;

        /// Gentle near the middle for aiming, with a little extra turn speed when the stick is held right over.
        Vector2 StickLook(Vector2 s, float dt)
        {
            float m = s.magnitude;
            if (m < 0.02f) { _stickRamp = 0f; return Vector2.zero; }
            _stickRamp = m > 0.92f ? Mathf.MoveTowards(_stickRamp, 1f, dt * 2.2f) : Mathf.MoveTowards(_stickRamp, 0f, dt * 6f);
            float curve = Mathf.Lerp(m, m * m * m, 0.6f) / m;
            float rate = curve * ControlSettings.StickSensitivity * (Controls.AimHeld ? 0.5f : 1f + 0.35f * _stickRamp) * Mathf.Clamp(LookFriction, 0.3f, 1f);
            return new Vector2(s.x * StickYaw, s.y * StickPitch) * (rate * dt);
        }

        static float Axis(KeyControl a, KeyControl b) => a.isPressed || b.isPressed ? 1f : 0f;

        static void Clear()
        {
            LetGo();
            Controls.MenuMove = Vector2.zero;
            Controls.PauseDown = Controls.ConfirmDown = Controls.BackDown = false;
        }

        /// Everything that steers the captain.
        static void LetGo()
        {
            Controls.Move = Controls.Look = Controls.PointMouse = Controls.PointStick = Vector2.zero; Controls.EmoteHeld = Controls.CargoHeld = Controls.UseDown = Controls.UseHeld = Controls.BookDown = Controls.PeeDown = Controls.PeeHeld = false;
            Controls.JumpDown = Controls.SprintHeld = Controls.GrabDown = Controls.GrabHeld = Controls.DropDown = Controls.AimHeld = false;
            Controls.ThrowDown = Controls.BraceHeld = Controls.WhistleDown = false;
            JumpHeld = ThrowHeld = DebugViewDown = false;
        }

        // ------------------------------------------------------------------ cursor

        /// Locked while the captain is being steered; free (but hidden on a gamepad) for menus and the haul screen.
        void TickCursor()
        {
            bool play = _focused && !Run.Paused && !Run.MenuOpen && Run.State != RunState.Title && Run.State != RunState.Haul;
            var want = play ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != want) { Cursor.lockState = want; _skipMouse = 2; }
            bool show = !play && !Controls.UsingGamepad;
            if (Cursor.visible != show) Cursor.visible = show;
        }

        // ------------------------------------------------------------------ prompts

        static bool IsPlayStation(Gamepad p)
        {
            if (p == null) return false;
            if (p is DualShockGamepad) return true;
            var d = p.description;
            return Has(d.product, "DualSense") || Has(d.product, "DualShock") || Has(d.manufacturer, "Sony");
        }

        static bool Has(string s, string part) => s != null && s.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0;

        string Glyph(Act a)
        {
            if (!Controls.UsingGamepad)
                switch (a)
                {
                    case Act.Move: return "WASD";
                    case Act.Look: return "Mouse";
                    case Act.Jump: return "Space";
                    case Act.Sprint: return "Shift";
                    case Act.Grab: return "E";
                    case Act.Drop: return "Q";
                    case Act.Aim: return "Right click";
                    case Act.Throw: return "Left click";
                    case Act.Brace: return "Ctrl";
                    case Act.Whistle: return "F";
                    case Act.Emote: return "T";
                    case Act.Use: return "R";
                    case Act.Cargo: return "Tab";
                    case Act.Book: return "B";
                    case Act.Pee: return "P";
                    case Act.Pause: return "Esc";
                    case Act.Confirm: return "Enter";
                    default: return "Esc";
                }
            bool ps = IsPlayStation(_pad);
            switch (a)
            {
                case Act.Move: return ps ? "L" : "LS";
                case Act.Look: return ps ? "R" : "RS";
                case Act.Jump: case Act.Confirm: return ps ? "\u00D7" : "A";
                case Act.Sprint: return ps ? "L3" : "LS";
                case Act.Grab: return ps ? "\u25A1" : "X";
                case Act.Drop: case Act.Back: return ps ? "\u25CB" : "B";
                case Act.Aim: return ps ? "L2" : "LT";
                case Act.Throw: return ps ? "R2" : "RT";
                case Act.Brace: return ps ? "L1" : "LB";
                case Act.Whistle: return ps ? "R1" : "RB";
                case Act.Emote: return "Up";
                case Act.Cargo: return "Down"; case Act.Book: return "Right"; case Act.Pee: return "Left";
                case Act.Use: return ps ? "\u25B3" : "Y";
                default: return ps ? "Options" : "Menu";
            }
        }

        // ------------------------------------------------------------------ rumble and lightbar

        struct Pulse { public float Low, High, Left, Length; }
        readonly List<Pulse> _pulses = new List<Pulse>(8);
        float _sentLow, _sentHigh, _nextSend, _callerColourUntil;
        Color _callerColour, _sentColour;
        bool _colourDirty = true, _zeroAgain, _released;

        static readonly Color Calm = new Color(0.02f, 0.28f, 0.75f), Amber = new Color(1f, 0.42f, 0f), Red = new Color(1f, 0.02f, 0f), Resting = new Color(0f, 0.02f, 0.18f);

        void AddRumble(float low, float high, float seconds)
        {
            if (!Controls.UsingGamepad || Run.Paused || seconds <= 0f) return;
            if (_pulses.Count >= 8) _pulses.RemoveAt(0);
            _pulses.Add(new Pulse { Low = Mathf.Clamp01(low), High = Mathf.Clamp01(high), Left = seconds, Length = seconds });
        }

        /// A colour asked for by the game wins over the countdown for half a second; keep calling to hold it.
        void SetLightbar(Color c) { _callerColour = c; _callerColourUntil = Time.unscaledTime + 0.5f; }

        Color WantedColour()
        {
            if (Run.Paused || !_focused) return Resting;
            if (Time.unscaledTime < _callerColourUntil) return _callerColour;
            if (Run.State != RunState.Scramble) return Run.State == RunState.Leap ? Red : Calm;
            float left = Run.Remaining;
            var c = left > 30f ? Color.Lerp(Amber, Calm, (left - 30f) / 25f) : Color.Lerp(Red, Amber, (left - 8f) / 22f);
            // In the last ten seconds it beats once a second, then twice.
            if (left < 10f) c *= Mathf.Lerp(0.25f, 1f, 1f - Mathf.Repeat(-left * (left < 4f ? 2f : 1f), 1f));
            return c;
        }

        void TickHaptics(float dt)
        {
            float low = 0f, high = 0f;
            for (int i = _pulses.Count - 1; i >= 0; i--)
            {
                var p = _pulses[i];
                p.Left -= dt;
                if (p.Left <= 0f) { _pulses.RemoveAt(i); continue; }
                float fade = Mathf.Clamp01(p.Left / (p.Length * 0.5f));
                low = Mathf.Max(low, p.Low * fade); high = Mathf.Max(high, p.High * fade);
                _pulses[i] = p;
            }
            if (Run.Paused) { _pulses.Clear(); low = high = 0f; }
            low *= ControlSettings.RumbleStrength; high *= ControlSettings.RumbleStrength;
            if (_pad == null || !_pad.added || !_focused) return;

            // A pad can only take one report at a time and silently drops the next, so send one thing per tick.
            if (Time.unscaledTime < _nextSend) return;
            var colour = WantedColour();
            var light = _pad as DualShockGamepad;
            bool stop = low < 0.01f && high < 0.01f;
            bool motors = Mathf.Abs(low - _sentLow) > 0.02f || Mathf.Abs(high - _sentHigh) > 0.02f || (stop && (_sentLow > 0f || _sentHigh > 0f)) || _zeroAgain;
            bool paint = light != null && (_colourDirty || Mathf.Abs(colour.r - _sentColour.r) + Mathf.Abs(colour.g - _sentColour.g) + Mathf.Abs(colour.b - _sentColour.b) > 0.03f);
            if (motors)
            {
                if (stop) { low = high = 0f; _zeroAgain = !_zeroAgain; } else _zeroAgain = false;
                _pad.SetMotorSpeeds(low, high);
                _sentLow = low; _sentHigh = high;
                _released = false;
            }
            else if (paint)
            {
                light.SetLightBarColor(colour);
                _sentColour = colour; _colourDirty = false; _released = false;
            }
            else return;
            _nextSend = Time.unscaledTime + 0.03f;
        }

        void ReleaseHaptics()
        {
            if (_released) return;
            _released = true;
            _pulses.Clear();
            _sentLow = _sentHigh = 0f; _colourDirty = true;
            if (_pad != null && _pad.added) Silence(_pad);
        }

        static void Silence(Gamepad p)
        {
            p.SetMotorSpeeds(0f, 0f);
            // On a DualSense this report carries the stopped motors too, so either one arriving is enough.
            if (p is DualShockGamepad d) d.SetLightBarColor(Resting);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null; LookFriction = 1f; Clear();
            Controls.UsingGamepad = false;
            Controls.Glyph = a => a.ToString();
            Controls.Rumble = (l, h, s) => { };
            Controls.Lightbar = c => { };
        }
    }
}
