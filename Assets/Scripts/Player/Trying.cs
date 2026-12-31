using System;
using Ahoy.AtSea;
using UnityEngine;

namespace Ahoy
{
    /// What can be tried out before it is in the game, and what can be left out of it. The low half switches on; the same word sixteen bits up (Trying.Off) leaves it out.
    [Flags] public enum Trial : uint { None, Fishing = 1, Shark = 2, Island = 4, /* the bigger island with a cave in it, which seven in ten have */ Cave = 8, Fire = 16, /* with the fire, or nobody would want one */ Crabs = 32,
        /* not new things but a quicker way there: from Play straight out to sea, or to a beach, with a good haul and two of the crew */ AtSea = 64, Ashore = 128,
        /* things made by hand, their book, and showers to fill the rain catcher */ Making = 256, /* the map one draws; with making and fire */ Map = 512, /* the raft wears and is mended by hand; with making */ Wear = 1024,
        /* a second island to sail on to from the first */ SailOn = 2048,
        /* hunger and thirst that matter, falls, going down and being got up */ Hurt = 8192 }

    /// <summary>
    /// Switches for one run only: "Ahoy.exe -try shark,atsea,ashore" switches on, and "-try nofishing,noshark,noisland,nocave,nofire,nocrabs,nomaking,nomap,nowear,nosailon,nohurt" leaves out,
    /// any of them in any order; what is left out stays out. In the editor: the ticks under Ahoy > Try. Without either, this changes nothing at all. Online both must have the same game.
    /// </summary>
    public static class Trying
    {
        /// Where the editor's ticks are kept, until Unity is closed.
        public const string Ticks = "ahoy.try";
        static readonly Trial[] Each = { Trial.Fishing, Trial.Shark, Trial.Island, Trial.Cave, Trial.Fire, Trial.Crabs, Trial.AtSea, Trial.Ashore, Trial.Making, Trial.Map, Trial.Wear, Trial.SailOn, Trial.Hurt };
        /// These are only a way to begin: nothing to leave out.
        const Trial Ways = Trial.AtSea | Trial.Ashore;
        static string _unknown = ""; static bool? _wide, _dug;
        public static Trial Now { get; private set; }
        /// Without it.
        public static Trial Off(Trial t) => (Trial)((uint)(t & ~Ways) << 16);
        static bool Out(Trial t) => (Now & Off(t)) != 0;
        /// For the greeting of two: the same for the same game. What is in it anyway makes no difference, however it was asked for.
        public static ushort Differs => (ushort)((uint)Now >> 16 | (uint)(Now & Ways) | ((Now & Trial.Shark) != 0 && !Out(Trial.Shark) ? 1u << 15 : 0u));

        /// The minute on the ship is left out. / They begin just off the island's beach.
        public static bool Afloat => (Now & (Trial.AtSea | Trial.Ashore)) != 0;
        public static bool Ashore => (Now & Trial.Ashore) != 0;

        /// For the corner of the menu: "trying: fishing, shark", or nothing.
        public static string Words
        {
            get
            {
                string s = ""; foreach (var t in Each) if (Out(t) || (Now & t) != 0) s += (s.Length > 0 ? ", " : "") + (Out(t) ? "no " : "") + t.ToString().ToLowerInvariant();
                if (_unknown.Length > 0) s += (s.Length > 0 ? ", " : "nothing, ") + "don't know " + _unknown; return s.Length > 0 ? "trying: " + s : "";
            }
        }

        /// What follows -try, up to the next word with a dash. Commas, spaces or both between them.
        public static Trial Read(string[] args, out string unknown)
        {
            var found = Trial.None; unknown = "";
            for (int i = 0; args != null && i < args.Length; i++)
            {
                if (!string.Equals(args[i], "-try", StringComparison.OrdinalIgnoreCase)) continue;
                for (int k = i + 1; k < args.Length && !args[k].StartsWith("-", StringComparison.Ordinal); k++)
                    foreach (var word in args[k].Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var t = Array.Find(Each, e => string.Equals(e.ToString(), word, StringComparison.OrdinalIgnoreCase)); if (t == Trial.None) t = Off(Array.Find(Each, e => string.Equals("no" + e, word, StringComparison.OrdinalIgnoreCase)));
                        if (t != Trial.None) found |= t; else unknown += (unknown.Length > 0 ? ", " : "") + word;
                    }
            }
            return found;
        }

        /// After every switch has gone back to what it is without this, and before anything looks at one.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Start()
        {
            var t = Read(Environment.GetCommandLineArgs(), out _unknown);
#if UNITY_EDITOR
            t |= (Trial)(uint)UnityEditor.SessionState.GetInt(Ticks, 0);
#endif
            Turn(t);
        }

        /// What is left out wins over what is switched on. The two switches that don't go back by themselves are put back here.
        internal static void Turn(Trial t)
        {
            Now = t; if (_wide.HasValue) { IslandShape.Bigger = _wide.Value; _wide = null; } if (_dug.HasValue) { IslandShape.Caves = _dug.Value; _dug = null; }
            if ((t & Trial.Fishing) != 0) Fishing.Enabled = true;
            if ((t & Trial.Shark) != 0) { In(LegMore.Shark); Swing.Enabled = true; SharkMemory.Always = true; }
            if ((t & (Trial.Fire | Trial.Crabs | Trial.Map)) != 0) In(LegMore.Fire);
            if ((t & Trial.Crabs) != 0) In(LegMore.Crabs);
            if ((t & (Trial.Making | Trial.Map | Trial.Wear)) != 0) In(LegMore.Making);
            if ((t & Trial.SailOn) != 0) OpenSea.SailOn = true;
            if ((t & (Trial.Island | Trial.Cave)) != 0) Widen(true);
            if ((t & Trial.Cave) != 0) Dig(true);

            if ((t & Trial.Hurt) != 0) In(LegMore.Body);

            if (Out(Trial.Hurt)) Without(LegMore.Body);
            if (Out(Trial.Fishing)) Fishing.Enabled = false;
            if (Out(Trial.Shark)) { Without(LegMore.Shark); SharkMemory.Always = false; }
            if (Out(Trial.Fire)) Without(LegMore.Fire | LegMore.Crabs);
            if (Out(Trial.Crabs)) Without(LegMore.Crabs);
            if (Out(Trial.Making)) Without(LegMore.Making);
            if (Out(Trial.Map)) In(LegMore.NoMap);
            if (Out(Trial.Wear)) In(LegMore.NoWear);
            if (Out(Trial.SailOn)) OpenSea.SailOn = false;
            if (Out(Trial.Island)) { Widen(false); Dig(false); }
            if (Out(Trial.Cave)) Dig(false);
        }
        static void In(LegMore m) { OpenSea.Alone |= m; OpenSea.ForTwo |= m; }
        static void Without(LegMore m) { OpenSea.Alone &= ~m; OpenSea.ForTwo &= ~m; }
        static void Widen(bool on) { if (IslandShape.Bigger == on) return; _wide ??= IslandShape.Bigger; IslandShape.Bigger = on; }
        static void Dig(bool on) { if (IslandShape.Caves == on) return; _dug ??= IslandShape.Caves; IslandShape.Caves = on; }
    }
}
