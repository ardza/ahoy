using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// Where something can be made.
    public enum CraftPlace : byte { Any, Raft, Ashore }

    /// <summary>
    /// One thing that can be made by holding things together. One part has to be in somebody's hands; the rest may be in their other hand or a pocket,
    /// lying by them, stowed on the raft where they stand, or in the friend's hands.
    /// </summary>
    public sealed class Craft
    {
        public readonly string Id, Name; public readonly float Seconds;
        /// Item ids. "a|b" is either of them, "fish" is any fish, "fire" is something that burns near enough to light a thing with.
        public readonly string[] Parts;
        /// Not used up. May be all of them.
        public string[] Keeps = Array.Empty<string>();
        public CraftPlace Where;
        /// What goes into the hands of whoever made it. Leave it out when Done does something else.
        public string Gives;
        /// Whether there is any use for it here and now. Asked on both PCs. / Seconds, where those depend on the moment. / What the hands turn to, instead of the other part.
        public Func<LegSea, IPlayer, bool> Can; public Func<LegSea, IPlayer, float> Takes; public Func<LegSea, IPlayer, Vector3> At;
        /// Only on the PC that leads. who: 0 the host or a lone captain, 1 the guest. False: nothing came of it, and nothing is used up. The parts' numbers are in LegMaking.Using.
        public Func<LegSea, int, bool> Done;
        /// Made in some other way, and here only so that the book can show it.
        public bool Told;

        public Craft(string id, string name, float seconds, params string[] parts) { Id = id; Name = name; Seconds = seconds; Parts = parts; }

        public bool Kept(int part) { foreach (var k in Keeps) if (Is(k, Parts[part]) || Is(Parts[part], k)) return true; return false; }
        /// Is this thing good for that part?
        public static bool Is(string part, string id)
        {
            if (part == id) return true; if (id == null) return false; if (part == "fish") return ItemCatalog.IsFish(id);
            for (int from = 0; from <= part.Length;) { int to = part.IndexOf('|', from); if (to < 0) { if (from == 0) return false; to = part.Length; } if (to - from == id.Length && string.CompareOrdinal(part, from, id, 0, id.Length) == 0) return true; from = to + 1; }
            return false;
        }
    }

    /// <summary>
    /// Everything that can be made by hand. The place in the list is what goes on the wire and in LegState.Made: new ones at the end, 32 at most. The book keeps
    /// them by Id. Nothing on screen may ever show from this list what somebody hasn't made yet.
    /// </summary>
    public static class Crafts
    {
        static readonly string[] Blades = { "cutlass|saw" }, Cloth = { "sailcloth|blanket" };
        internal static readonly Craft[] All =
        {
            new Craft("pole", "Fishing pole", 0.9f, "branch", "hooks") { Gives = "pole" }, // with both in the hands a tap will do: CaptainUse
            new Craft("fire", "Fire", 0f, "driftwood") { Told = true },               // LegFire
            new Craft("stew", "Stew", 0f, "pot", "fish", "limes") { Told = true },    // over the fire: LegFire
            new Craft("rope", "Rope", 2.2f, "vine", "vine") { Gives = "rope" },
            new Craft("rain_catcher", "Rain catcher", 1.6f, "sailcloth", "barrel") { Where = CraftPlace.Raft, Done = (sea, who) => sea.Making.Rig(RigKind.Catcher) },
            new Craft("tarred_patch", "Tarred patch", 2f, "tar", "sailcloth") { Keeps = new[] { "sailcloth" }, Where = CraftPlace.Raft, Can = (sea, p) => Patch.Near(sea, p.Transform.position), Done = (sea, who) => Patch.Put(sea, LegMaking.Who(who).Transform.position) },
            new Craft("float", "Float", 2f, "barrel", "rope") { Where = CraftPlace.Raft, Done = (sea, who) => sea.Making.Rig(RigKind.Float) },
            new Craft("blanket_sail", "Sail", 1.8f, "oar", "sailcloth|blanket") { Where = CraftPlace.Raft, Done = (sea, who) => sea.Making.Rig(RigKind.Sail) },
            new Craft("shark_lure", "Shark lure", 1.4f, "fish", "rope") { Where = CraftPlace.Raft, Can = (sea, p) => (sea.State.More & LegMore.Shark) != 0, Done = (sea, who) => sea.Making.Rig(RigKind.Lure) },
            new Craft("spear", "Spear", 2.4f, "branch", "cutlass|saw") { Keeps = Blades, Gives = "spear" },
            new Craft("torch", "Torch", 1.6f, "branch", "sailcloth|blanket") { Keeps = Cloth, Gives = "torch" }, // a strip off the edge
            new Craft("map", "Map", 1.2f, "charcoal", "sailcloth|bark") { Keeps = new[] { "sailcloth" }, Can = (sea, p) => sea.Chart != null, Done = (sea, who) => sea.Chart.Begin(sea.Making.Using[1] == ItemCatalog.BarkNumber), Gives = "map" }, // a piece cut from the cloth: LegChart
        };

        public static int Find(string id) { for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return i; return -1; }
        /// What each of the crew knows already: docs/crew.md.
        public static IEnumerable<string> KnownBy(string mate)
        {
            switch (mate) { case "oda": yield return "float"; yield return "tarred_patch"; break; case "doc": yield return "stew"; yield return "rain_catcher"; break; case "pip": yield return "blanket_sail"; break; }
        }
    }
}
