using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// What the sea has carried into the cave by the pool, and what lies in the dark at the back of the pocket. Only where the sea is led: the host tells the other PC.
    sealed class LegCave
    {
        // Worth the walk, best first. What went down with her and came up nowhere else.
        internal static readonly string[] Carried = { "harpoon", "cutlass", "sailcloth", "hammer", "spyglass", "docbag", "rope", "saw", "shovel", "tar", "limes", "concertina", "candlestick", "hats", "spoon" };
        readonly LegSea sea; int laid; List<int> things;
        public LegCave(LegSea s) { sea = s; }

        /// Call each frame after the hut's things are laid. False when there is nothing left to do.
        public bool Tick()
        {
            var c = sea.Plan.Shape.Under; if (c == null) return false;
            things ??= Pick(sea.Leg.Voyage.StillLeft, Here(), sea.Plan.Seed);
            if (laid >= things.Count) return false;
            int n = things[laid]; var at = laid++ == 0 ? c.OnStrand : c.InPocket; if (n < 0) return true; var island = sea.Island.transform;
            ItemSpawner.Lie(ItemCatalog.Numbered(n), island.TransformPoint(at), Vector3.up, Hash.Unit(Hash.Mix(sea.Plan.Seed, (uint)n)) * 360f, out var pos, out var rot);
            if (ItemSpawner.Bring(n, pos, rot, sea.transform) != null) Net.Duo.WashUp(n, pos, rot);
            return true;
        }

        HashSet<int> Here() => Here(sea);
        /// Numbers of what is somewhere already.
        internal static HashSet<int> Here(LegSea sea)
        {
            var had = new HashSet<int>(); foreach (var i in ItemSpawner.Live) if (i != null && i.Number >= 0 && (i.Aboard || i.Held || i.transform.IsChildOf(sea.transform))) had.Add(i.Number); // the rest went down with her
            foreach (var a in sea.Leg.Shore.Washed) had.Add(a.Number); had.Add(sea.Leg.Voyage.InChest);
            for (int i = 0; i < sea.State.PieceCount; i++) { int k = sea.State.Pieces[i].Kind - LegPlan.FirstItem; if (k >= 0) had.Add(k); }
            return had;
        }

        /// What lies on the strand and what in the pocket, by number, or -1. here: numbers that are somewhere already.
        internal static List<int> Pick(List<int> left, HashSet<int> here, uint seed)
        {
            int strand = -1, pocket = -1; foreach (var id in Carried) { int n = ItemCatalog.All.FindIndex(d => d.Id == id); if (left.Contains(n) && !here.Contains(n)) { if (strand < 0) strand = n; else { pocket = n; break; } } }
            // In the pocket rather something of whoever lived in the hut. Never the rum: there is one jug in the world, and the hut may have it.
            int first = ItemCatalog.All.Count + ItemCatalog.Driftwood, from = (int)(Hash.Mix(seed, 0x90Cu) % (uint)ItemCatalog.Old.Length);
            for (int i = 0; i < ItemCatalog.Old.Length; i++) { int k = (from + i) % ItemCatalog.Old.Length; if (ItemCatalog.Old[k].Id != "rum" && !here.Contains(first + k)) { pocket = first + k; break; } }
            return new List<int> { strand, pocket };
        }
    }
}
