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
        /// Before anything else that could be made there: the place itself asks for it.
        public bool First;
        /// With nothing at all in the hands. / It goes on for as long as the button is held.
        public bool Bare, Again;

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
            new Craft("stew", "Stew", 0f, "pot", "fish") { Told = true },    // over the fire: LegFire
            new Craft("rope", "Rope", 2.2f, "vine", "vine") { Gives = "rope" },
            new Craft("rain_catcher", "Rain catcher", 1.6f, "sailcloth", "barrel") { Where = CraftPlace.Raft, Done = (sea, who) => sea.Making.Rig(RigKind.Catcher) },
            new Craft("tarred_patch", "Tarred patch", 2f, "tar", "sailcloth") { First = true, Keeps = new[] { "tar", "sailcloth" }, Takes = (sea, p) => Patch.Takes(sea, 2f), At = (sea, p) => Patch.At(sea, p, MendWith.TarredCloth), Where = CraftPlace.Raft, Can = (sea, p) => Patch.Near(sea, p.Transform.position), Done = (sea, who) => Patch.Put(sea, LegMaking.Who(who).Transform.position) },
            new Craft("float", "Float", 2f, "barrel", "rope") { Where = CraftPlace.Raft, Done = (sea, who) => sea.Making.Rig(RigKind.Float) },
            new Craft("blanket_sail", "Sail", 1.8f, "oar", "sailcloth|blanket") { Where = CraftPlace.Raft, Done = (sea, who) => sea.Making.Rig(RigKind.Sail) },
            new Craft("shark_lure", "Shark lure", 1.4f, "fish", "rope") { Where = CraftPlace.Raft, Can = (sea, p) => (sea.State.More & LegMore.Shark) != 0, Done = (sea, who) => sea.Making.Rig(RigKind.Lure) },
            new Craft("spear", "Spear", 2.4f, "branch", "cutlass|saw") { Keeps = Blades, Gives = "spear" },
            new Craft("torch", "Torch", 1.6f, "branch", "sailcloth|blanket") { Keeps = Cloth, Gives = "torch" }, // a strip off the edge
            // Mending the raft: Patch. What is kept wears out by itself (RaftMind.Uses).
            new Craft("lashing", "Lashing", 2.6f, "rope") { Keeps = new[] { "rope" }, First = true, Where = CraftPlace.Raft, Can = (sea, p) => Patch.Any(sea, p, MendWith.Rope), Takes = (sea, p) => Patch.Takes(sea, 2.6f), At = (sea, p) => Patch.At(sea, p, MendWith.Rope), Done = (sea, who) => Patch.Put(sea, who, MendWith.Rope) },
            // On the sand, where an old log is within reach, that one before a broken one: it does more for her. Build.
            new Craft("fresh_log", "Fresh log for an old one", Build.RenewSeconds, "driftwood") { First = true, Where = CraftPlace.Raft, Can = Build.CanRenew, Takes = (sea, p) => Build.Takes(sea, Build.RenewSeconds), At = Build.RenewAt, Done = Build.Renew },
            new Craft("lashed_log", "Lashed driftwood", 3.0f, "driftwood") { First = true, Where = CraftPlace.Raft, Can = (sea, p) => Patch.Any(sea, p, MendWith.Wood), Takes = (sea, p) => Patch.Takes(sea, 3.0f), At = (sea, p) => Patch.At(sea, p, MendWith.Wood), Done = (sea, who) => Patch.Put(sea, who, MendWith.Wood) },
            new Craft("nailed_board", "Nailed board", 2.4f, "hammer", "driftwood") { Keeps = new[] { "hammer" }, First = true, Where = CraftPlace.Raft, Can = (sea, p) => Patch.Any(sea, p, MendWith.Nails), Takes = (sea, p) => Patch.Takes(sea, 2.4f), At = (sea, p) => Patch.At(sea, p, MendWith.Nails), Done = (sea, who) => Patch.Put(sea, who, MendWith.Nails) },
            new Craft("nailed_plank", "Nailed plank", 2.4f, "hammer") { Keeps = new[] { "hammer" }, First = true, Where = CraftPlace.Raft, Can = (sea, p) => sea.State.Planks > 0 && Patch.Any(sea, p, MendWith.Nails), Takes = (sea, p) => Patch.Takes(sea, 2.4f), At = (sea, p) => Patch.At(sea, p, MendWith.Nails), Done = (sea, who) => Patch.Put(sea, who, MendWith.Nails) },
            new Craft("tarred_seam", "Tarred seam", 2.2f, "tar") { Keeps = new[] { "tar" }, First = true, Where = CraftPlace.Raft, Can = (sea, p) => Patch.Any(sea, p, MendWith.Tar), Takes = (sea, p) => Patch.Takes(sea, 2.2f), At = (sea, p) => Patch.At(sea, p, MendWith.Tar), Done = (sea, who) => Patch.Put(sea, who, MendWith.Tar) },
            new Craft("stuffed_leak", "Rag in a leak", 2.0f, "sailcloth") { Keeps = new[] { "sailcloth" }, First = true, Where = CraftPlace.Raft, Can = (sea, p) => Patch.Any(sea, p, MendWith.Cloth), Takes = (sea, p) => Patch.Takes(sea, 2.0f), At = (sea, p) => Patch.At(sea, p, MendWith.Cloth), Done = (sea, who) => Patch.Put(sea, who, MendWith.Cloth) },
            new Craft("pillow_leak", "Pillow in a leak", 1.2f, "pillow") { First = true, Where = CraftPlace.Raft, Can = (sea, p) => Patch.Any(sea, p, MendWith.Pillow), Takes = (sea, p) => Patch.Takes(sea, 1.2f), At = (sea, p) => Patch.At(sea, p, MendWith.Pillow), Done = (sea, who) => Patch.Put(sea, who, MendWith.Pillow) },
            // Another raft, and water over the side: Build.
            new Craft("laid_log", "Log for a raft", Build.LaySeconds, "driftwood") { First = true, Can = Build.CanLay, Takes = (sea, p) => Build.Takes(sea, Build.LaySeconds), At = Build.LayAt, Done = Build.Lay },
            new Craft("tied_logs", "Logs tied together", Build.TieSeconds, "rope") { Keeps = new[] { "rope" }, First = true, Can = Build.CanTie, Takes = (sea, p) => Build.Takes(sea, Build.TieSeconds), At = Build.TieAt, Done = Build.Tie },
            new Craft("bailing", "Bailing", Build.PotSeconds, "pot") { Keeps = new[] { "pot" }, First = true, Again = true, Where = CraftPlace.Raft, Can = Build.CanBail, At = Build.BailAt, Done = (sea, who) => Build.Bail(sea, who, Build.PotTakes) },
            new Craft("bailing_hands", "Bailing by hand", Build.HandsSeconds) { Bare = true, First = true, Again = true, Where = CraftPlace.Raft, Can = Build.CanBail, At = Build.BailAt, Done = (sea, who) => Build.Bail(sea, who, Build.HandsTake) },
            new Craft("map", "Map", 1.2f, "charcoal", "sailcloth|bark") { Keeps = new[] { "sailcloth" }, Can = (sea, p) => sea.Chart != null, Done = (sea, who) => sea.Chart.Begin(sea.Making.Using[1]), Gives = "map" }, // a piece cut from the cloth; the bark is all used up: LegChart
        };

        public static int Find(string id) { for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return i; return -1; }
        /// What each of the crew knows already: docs/crew.md.
        public static IEnumerable<string> KnownBy(string mate)
        {
            switch (mate) { case "oda": yield return "float"; yield return "tarred_patch"; break; case "doc": yield return "stew"; yield return "rain_catcher"; break; case "pip": yield return "blanket_sail"; yield return "shark_lure"; break; }
        }
    }
}
