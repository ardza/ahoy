using System;
using System.Collections.Generic;

namespace Ahoy.AtSea
{
    /// One thing two or three items make when held together. Uses may be item ids, or fish or fire.
    public sealed class Recipe
    {
        public readonly string Makes, Name; public readonly string[] Uses;
        internal Recipe(string makes, string name, params string[] uses) { Makes = makes; Name = name; Uses = uses; }
        /// True if these are all here. A thing needed once is needed once.
        public bool CanMake(ICollection<string> have) { foreach (var u in Uses) if (!have.Contains(u)) return false; return true; }
        /// True if these are exactly the parts, in any order.
        internal bool Is(IReadOnlyList<string> held)
        {
            if (held.Count != Uses.Length) return false;
            foreach (var u in Uses) { bool found = false; for (int i = 0; i < held.Count; i++) found |= held[i] == u; if (!found) return false; }
            return true;
        }
    }

    /// <summary>
    /// What fits with what. Gameplay asks TryMake when the player holds things together; there is deliberately no way to list the table from
    /// outside, so nothing on screen can hint at what has not been found.
    /// </summary>
    public static class Combinations
    {
        static readonly Recipe[] table =
        {
            new Recipe("rain_catcher", "Rain catcher", "sailcloth", "barrel"),
            new Recipe("float", "Float under the raft", "barrel", "rope"),
            new Recipe("shark_lure", "Towed shark lure", "saltpork", "rope"),
            new Recipe("glowing_trap", "Glowing trap", "lantern", "net"),
            new Recipe("fire_harpoon", "Fire harpoon", "harpoon", "rum", "fire"),
            new Recipe("mast_light", "Mast light", "chandelier", "rope"),
            new Recipe("tarred_patch", "Tarred patch", "tar", "sailcloth"),
            new Recipe("blanket_sail", "Blanket sail", "blanket", "oar"),
            new Recipe("stew", "Stew", "pot", "fish", "limes"),
        };

        /// What these things make together, in any order, or null. Does not record anything: tell the Notebook once it has been made.
        public static Recipe TryMake(params string[] held) { foreach (var r in table) if (r.Is(held)) return r; return null; }

        /// True if one more thing could still turn these into something: three-part makes are found one step at a time. The hands may show it.
        public static bool Promising(params string[] held)
        {
            foreach (var r in table)
            {
                if (held.Length == 0 || held.Length >= r.Uses.Length) continue;
                bool all = true; for (int i = 0; i < held.Length; i++) all &= Array.IndexOf(r.Uses, held[i]) >= 0 && Array.IndexOf(held, held[i]) == i;
                if (all) return true;
            }
            return false;
        }

        internal static Recipe Find(string makes) { foreach (var r in table) if (r.Makes == makes) return r; return null; }
    }

    /// <summary>
    /// The captain's notebook: what this player has made at least once, oldest first. Kept apart from the voyage save, because Wren
    /// remembers every sinking. It never says what is missing or how many there are.
    /// </summary>
    public sealed class Notebook
    {
        readonly List<Recipe> pages = new List<Recipe>();
        public IReadOnlyList<Recipe> Pages => pages;
        /// A new page went in. For the pencil scratch and the turned corner.
        public event Action<Recipe> Written;
        /// Any change worth keeping: write Save() to disk.
        public event Action Changed;

        public Notebook(string saved = null) { Load(saved); }

        /// Call every time something is made. True only the first time.
        public bool Made(Recipe r)
        {
            if (r == null || pages.Contains(r)) return false;
            pages.Add(r); Written?.Invoke(r); Changed?.Invoke(); return true;
        }
        public bool Knows(string makes) { foreach (var p in pages) if (p.Makes == makes) return true; return false; }

        /// The pages that could be made right now with what is to hand. Clears and fills the list it is given.
        public void CanMake(ICollection<string> have, List<Recipe> into) { into.Clear(); foreach (var p in pages) if (p.CanMake(have)) into.Add(p); }

        public string Save() { var l = new List<string>(); foreach (var p in pages) l.Add(p.Makes); return "1:" + string.Join(",", l); }

        /// Reads what Save wrote. Unknown names and damage are skipped, so an old notebook never fails to open.
        public void Load(string text)
        {
            pages.Clear(); if (string.IsNullOrEmpty(text) || !text.StartsWith("1:")) return;
            foreach (var id in text.Substring(2).Split(',')) { var r = Combinations.Find(id.Trim()); if (r != null && !pages.Contains(r)) pages.Add(r); }
        }
    }
}
