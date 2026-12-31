// A keyboard, a mouse and a pad to press, for the game's own InputReader.
using System;
using System.Collections.Generic;
namespace UnityEngine.InputSystem.Controls
{
    public class ButtonControl { public bool Down, Was; public bool isPressed => Down; public bool wasPressedThisFrame => Down && !Was; public float ReadValue() => Down ? 1f : 0f; }
    public sealed class KeyControl : ButtonControl { } public sealed class Vector2Control { public Vector2 Now; public Vector2 ReadValue() => Now; }
    public sealed class DpadControl { public readonly ButtonControl up = new ButtonControl(), down = new ButtonControl(), left = new ButtonControl(), right = new ButtonControl(); }
}
namespace UnityEngine.InputSystem
{
    using Controls;
    public enum InputDeviceChange { Added, Removed, Disconnected, Reconnected, Enabled }
    public struct InputDeviceDescription { public string product, manufacturer; }
    public class InputDevice { public bool added = true; public InputDeviceDescription description; }
    public static class InputSystem { public static event Action<InputDevice, InputDeviceChange> onDeviceChange { add { } remove { } } }
    public sealed class Keyboard : InputDevice
    {
        public static Keyboard current; static KeyControl K() => new KeyControl();
        public readonly KeyControl tKey = K(), tabKey = K(), bKey = K(), pKey = K(), rKey = K(), dKey = K(), rightArrowKey = K(), aKey = K(), leftArrowKey = K(), wKey = K(), upArrowKey = K(), sKey = K(), downArrowKey = K(), spaceKey = K(), leftShiftKey = K(), rightShiftKey = K(), eKey = K(), qKey = K(), leftCtrlKey = K(), cKey = K(), fKey = K(), escapeKey = K(), enterKey = K(), numpadEnterKey = K(), backspaceKey = K(), f3Key = K(), anyKey = K();
        public ButtonControl[] All => new ButtonControl[] { tKey, tabKey, bKey, pKey, rKey, dKey, aKey, wKey, sKey, spaceKey, leftShiftKey, eKey, qKey, fKey, escapeKey, enterKey };
    }
    public sealed class Mouse : InputDevice { public static Mouse current; public readonly Vector2Control delta = new Vector2Control(); public readonly ButtonControl leftButton = new ButtonControl(), rightButton = new ButtonControl(); }
    public class Gamepad : InputDevice
    {
        public static Gamepad current; public static readonly List<Gamepad> all = new List<Gamepad>(); static ButtonControl B() => new ButtonControl();
        public readonly ButtonControl buttonSouth = B(), buttonEast = B(), buttonWest = B(), buttonNorth = B(), leftShoulder = B(), rightShoulder = B(), leftTrigger = B(), rightTrigger = B(), startButton = B(), selectButton = B(), leftStickButton = B(), rightStickButton = B();
        public readonly DpadControl dpad = new DpadControl(); public readonly Vector2Control leftStick = new Vector2Control(), rightStick = new Vector2Control(); public float Low, High; public void SetMotorSpeeds(float low, float high) { Low = low; High = high; }
        public ButtonControl[] All => new[] { buttonSouth, buttonEast, buttonWest, buttonNorth, leftShoulder, rightShoulder, leftTrigger, rightTrigger, startButton, selectButton, leftStickButton, rightStickButton, dpad.up, dpad.down, dpad.left, dpad.right };
    }
}
namespace UnityEngine.InputSystem.DualShock { public sealed class DualShockGamepad : Gamepad { public void SetLightBarColor(Color c) { } } }
namespace UnityEngine { public enum CursorLockMode { None, Locked } public static class Cursor { public static CursorLockMode lockState; public static bool visible; } }
