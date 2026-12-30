using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// What this player has made at least once, the oldest first. Kept between runs, for Wren remembers every sinking. It never says what is missing or how many there are.
    /// </summary>
    public static class CraftBook
    {
        const string Key = "ahoy.recipes";
        static List<string> _pages;
        /// Something new went in.
        public static event Action<Craft> Written;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { _pages = null; Written = null; }

        /// Unknown names are left out, so an old book never fails to open.
        static List<string> Pages { get { if (_pages != null) return _pages; _pages = new List<string>(); foreach (var id in PlayerPrefs.GetString(Key, "").Split(',')) if (Crafts.Find(id) >= 0 && !_pages.Contains(id)) _pages.Add(id); return _pages; } }

        /// There is something in it.
        public static bool Begun => Pages.Count > 0;
        public static bool Knows(string id) => Pages.Contains(id);

        /// Every frame at sea. made: LegState.Made, which both PCs have.
        internal static void Learn(uint made)
        {
            for (int i = 0; made != 0 && i < Crafts.All.Length; i++, made >>= 1)
            {
                if ((made & 1) == 0 || Knows(Crafts.All[i].Id)) continue; Pages.Add(Crafts.All[i].Id);
                PlayerPrefs.SetString(Key, string.Join(",", Pages)); PlayerPrefs.Save(); Written?.Invoke(Crafts.All[i]);
            }
        }

        /// What the book shows now: their own pages, and after them what the crew aboard know and they don't.
        internal static void Open(IReadOnlyList<string> crew, List<(Craft Craft, string Mate)> into)
        {
            into.Clear(); foreach (var id in Pages) into.Add((Crafts.All[Crafts.Find(id)], null));
            if (crew != null) for (int i = 0; i < crew.Count; i++) foreach (var id in Crafts.KnownBy(crew[i])) { int n = Crafts.Find(id); if (n >= 0 && !into.Exists(e => e.Craft == Crafts.All[n])) into.Add((Crafts.All[n], crew[i])); }
        }

        /// Everything forgotten, with the hints.
        public static void Forget() { _pages = new List<string>(); PlayerPrefs.DeleteKey(Key); }
    }
}
