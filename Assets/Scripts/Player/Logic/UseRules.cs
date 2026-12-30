namespace Ahoy
{
    /// What a tap of Use does with a thing.
    public enum UseKind { None, Eat, Drink, Light, PutOut, /* a branch and the hooks into a pole */ Make }

    /// <summary>
    /// Which of the things a captain carries Use acts on, and what it does. In the hand, a thing does what anybody would expect of it. Out
    /// of a pocket nothing is ever used that wasn't plainly wanted. Numbers only, so it can be tried outside Unity.
    /// </summary>
    public static class UseRules
    {
        /// Fed or watered to here there is no room for more; below Wanting the sign shows (UI/NeedSigns).
        public const float Full = 0.98f, Wanting = 0.42f;

        /// left: helpings still in it. food and water: 1 full .. 0 empty.
        public static UseKind Of(string id, bool inHand, int left, bool lit, float food, float water)
        {
            float room = inHand ? Full : Wanting;
            switch (id)
            {
                case "hardtack": case "limes": case "fish_silver": case "fish_snapper": case "fish_tunny": return left > 0 && food < room ? UseKind.Eat : UseKind.None;
                case "water": case "rum": return left > 0 && water < room ? UseKind.Drink : UseKind.None;
                case "lantern": return !inHand ? UseKind.None : lit ? UseKind.PutOut : UseKind.Light;
                default: return UseKind.None;
            }
        }

        public static string Words(UseKind k)
        {
            switch (k) { case UseKind.Eat: return "Eat"; case UseKind.Drink: return "Drink"; case UseKind.Light: return "Light"; case UseKind.PutOut: return "Put out"; case UseKind.Make: return "Make a pole"; default: return ""; }
        }
    }

    /// <summary>The Use button. Without a spyglass a press acts at once. With one, a tap acts as it is let go, and held it raises the glass.</summary>
    public sealed class UsePress
    {
        public const float HoldSeconds = 0.2f;
        float _held = -1f;
        /// The glass is wanted at the eye.
        public bool Looking { get; private set; }

        /// down: pressed this frame. held: still down. glass: there is a spyglass and a hand for it. True once for a tap.
        public bool Tick(bool down, bool held, bool glass, float dt)
        {
            if (Looking) { if (!held || !glass) Cancel(); return false; }
            if (down) { if (!glass) { _held = -1f; return true; } _held = 0f; }
            if (_held < 0f) return false;
            if (!held) { _held = -1f; return true; }
            _held += dt;
            if (_held >= HoldSeconds) { _held = -1f; Looking = glass; }
            return false;
        }

        /// Lowered, and not raised again before the next press.
        public void Cancel() { _held = -1f; Looking = false; }
    }

    /// <summary>
    /// Grab at the raft's edge with cargo within reach: a tap takes the thing, held it is the paddle, as at any other bit of edge.
    /// </summary>
    public sealed class CargoPress
    {
        public const float HoldSeconds = 0.2f;
        float _held = -1f;
        public enum Out { Nothing, Wait, Take, Paddle }

        /// there: cargo is what Grab would take, and there is an edge to kneel at.
        public Out Tick(bool down, bool held, bool there, float dt)
        {
            if (down) _held = there ? 0f : -1f;
            if (_held < 0f) return Out.Nothing;
            if (!held) { _held = -1f; return Out.Take; }
            _held += dt;
            if (_held < HoldSeconds) return Out.Wait;
            _held = -1f; return Out.Paddle;
        }
        public void Cancel() => _held = -1f;
    }
}
