using System.Globalization;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// What the shark has been through, kept on the PC of whoever leads: always the same one, with the same scars, until it is killed.
    /// </summary>
    public static class SharkMemory
    {
        /// While it is only being tried out it is another shark: its scars don't stay on the real one.
        static string Key => Always ? "ahoy.shark.try" : "ahoy.shark";
        /// It comes in every crossing, the first too. For trying it out; never on in a build that is given away.
        public static bool Always;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Always = false;

        public static SharkLife Load()
        {
            var life = Read(PlayerPrefs.GetString(Key, ""));
            if (Always) { life.Crossings = Mathf.Max(1, life.Crossings); life.Without = 1; life.Gone = 0; }
            return life;
        }

        public static void Save(in SharkLife l) { PlayerPrefs.SetString(Key, Write(l)); PlayerPrefs.Save(); }

        public static string Write(in SharkLife l) => string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3} {4} {5}", l.Crossings, l.Without, l.Wounds, l.Scrapes, l.Gone, l.Before);

        /// Anything that isn't what Write makes is a shark nobody has met.
        public static SharkLife Read(string s)
        {
            var p = (s ?? "").Split(' '); var n = new int[6]; if (p.Length != n.Length) return default;
            for (int i = 0; i < n.Length; i++) if (!int.TryParse(p[i], NumberStyles.None, CultureInfo.InvariantCulture, out n[i])) return default;
            if (n[2] >= SharkRules.Deadly || n[3] >= 1 << SharkRules.MostScrapes || n[4] > SharkRules.GoneFor) return default;
            return new SharkLife { Crossings = n[0], Without = n[1], Wounds = (byte)n[2], Scrapes = (byte)n[3], Gone = n[4], Before = n[5] };
        }
    }
}
