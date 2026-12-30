using System;
using Ahoy.AtSea;
using UnityEngine;

namespace Ahoy
{
    /// What can be tried out before it is in the game. Goes on the wire: new ones at the end, sixteen at most.
    [Flags] public enum Trial : ushort { None, Fishing = 1, Shark = 2, Island = 4, /* the bigger island with a cave in it, which seven in ten have */ Cave = 8, Fire = 16, /* with the fire, or nobody would want one */ Crabs = 32,
        /* not new things but a quicker way there: from Play straight out to sea, or to a beach, with a good haul and two of the crew */ AtSea = 64, Ashore = 128,
        /* things made by hand, and showers to fill the rain catcher */ Making = 256,
        /* a second island to sail on to from the first */ SailOn = 512 }

    /// <summary>
    /// Things that aren't finished, switched on for one run only: "Ahoy.exe -try fishing,shark,island,cave,fire,crabs,atsea,ashore,making,sailon", any of them in any order. In the
    /// editor: the ticks under Ahoy > Try. Without either, this changes nothing at all. Online both must try the same things.
    /// </summary>
    public static class Trying
    {
        /// Where the editor's ticks are kept, until Unity is closed.
        public const string Ticks = "ahoy.try";
        static readonly Trial[] Each = { Trial.Fishing, Trial.Shark, Trial.Island, Trial.Cave, Trial.Fire, Trial.Crabs, Trial.AtSea, Trial.Ashore, Trial.Making, Trial.SailOn };
        static string _unknown = ""; static bool _widened, _dug;
        public static Trial Now { get; private set; }

        /// The minute on the ship is left out. / They begin just off the island's beach.
        public static bool Afloat => (Now & (Trial.AtSea | Trial.Ashore)) != 0;
        public static bool Ashore => (Now & Trial.Ashore) != 0;

        /// For the corner of the menu: "trying: fishing, shark", or nothing.
        public static string Words
        {
            get
            {
                string s = ""; foreach (var t in Each) if ((Now & t) != 0) s += (s.Length > 0 ? ", " : "") + t.ToString().ToLowerInvariant();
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
                        var t = Array.Find(Each, e => string.Equals(e.ToString(), word, StringComparison.OrdinalIgnoreCase));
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
            t |= (Trial)UnityEditor.SessionState.GetInt(Ticks, 0);
#endif
            Turn(t);
        }

        /// Only ever switches on. The two switches that don't go back by themselves are put back here.
        internal static void Turn(Trial t)
        {
            Now = t; if (_widened) { IslandShape.Bigger = false; _widened = false; } if (_dug) { IslandShape.Caves = false; _dug = false; }
            if ((t & Trial.Fishing) != 0) Fishing.Enabled = true;
            if ((t & Trial.Shark) != 0) { OpenSea.Alone |= LegMore.Shark; OpenSea.ForTwo |= LegMore.Shark; Swing.Enabled = true; SharkMemory.Always = true; }
            if ((t & (Trial.Fire | Trial.Crabs)) != 0) { OpenSea.Alone |= LegMore.Fire; OpenSea.ForTwo |= LegMore.Fire; }
            if ((t & Trial.Crabs) != 0) { OpenSea.Alone |= LegMore.Crabs; OpenSea.ForTwo |= LegMore.Crabs; }
            if ((t & Trial.Making) != 0) { OpenSea.Alone |= LegMore.Making; OpenSea.ForTwo |= LegMore.Making; }
            if ((t & Trial.SailOn) != 0) OpenSea.SailOn = true;
            if ((t & (Trial.Island | Trial.Cave)) != 0 && !IslandShape.Bigger) { IslandShape.Bigger = true; _widened = true; }
            if ((t & Trial.Cave) != 0 && !IslandShape.Caves) { IslandShape.Caves = true; _dug = true; }
        }
    }
}
