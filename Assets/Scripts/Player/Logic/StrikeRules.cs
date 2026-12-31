namespace Ahoy
{
    /// How a blow looks. Goes on the wire as the act's length, 0 to 5: new ones only at the end, and there is room for one more.
    public enum SwingKind { Boot, Shove, Slash, Stab, Beat }

    /// <summary>What striking with each thing is like, and how soon the next blow may come. Numbers only. What a blow does is decided by whoever is struck.</summary>
    public static class StrikeRules
    {
        /// From the press to the moment it lands, and until the arms are down again.
        public const float Contact = 0.15f, Seconds = 0.45f;

        /// Made for striking: these swing whenever Use is pressed. Anything else only when there is something to be driven off.
        public static bool Weapon(string id) => id == "cutlass" || id == "harpoon" || id == "oar" || id == "shovel" || id == "spear";
        public static SwingKind Kind(string id) => id == null ? SwingKind.Boot : id == "cutlass" ? SwingKind.Slash : id == "harpoon" || id == "spear" ? SwingKind.Stab : id == "oar" || id == "shovel" ? SwingKind.Beat : SwingKind.Shove;

        /// From one press to the next. A harpoon that missed has to be drawn back in, but only if there was something to miss.
        public static float Wait(string id, bool hit, bool threat) => id == "cutlass" ? 0.35f : (id == "harpoon" || id == "spear") && threat && !hit ? 1.8f : 0.5f;
        /// The better one of what is in two hands. Higher is better.
        public static int Rank(string id) => id == "harpoon" ? 6 : id == "spear" ? 5 : id == "cutlass" ? 4 : id == "oar" ? 3 : id == "shovel" ? 2 : 1;
    }

    /// <summary>One blow after another: pressed, landed once, ready again.</summary>
    public sealed class StrikeClock
    {
        float _since = 100f, _ready; bool _landed = true;
        string _with; bool _threat;
        /// Seconds since the press.
        public float Time => _since;
        public bool Busy => _since < StrikeRules.Seconds && _since < _ready;
        public bool Ready => _since >= _ready;

        public bool Begin(string with, bool threat)
        {
            if (!Ready) return false;
            _with = with; _threat = threat; _since = 0f; _landed = false; _ready = StrikeRules.Wait(with, true, threat); return true;
        }
        /// True on the one frame it lands. Say then whether it hit.
        public bool Tick(float dt) { if (_since < 100f) _since += dt; if (_landed || _since < StrikeRules.Contact) return false; _landed = true; return true; }
        public void Landed(bool hit) => _ready = StrikeRules.Wait(_with, hit, _threat);
        /// Knocked over or in the water before it landed: nothing comes of it.
        public void Cancel() { _landed = true; if (_since < StrikeRules.Seconds) _since = StrikeRules.Seconds; }
        public void Reset() { _since = 100f; _ready = 0f; _landed = true; }
    }
}
