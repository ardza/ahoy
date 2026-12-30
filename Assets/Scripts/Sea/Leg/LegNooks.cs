using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// What lies in the hidden places of the bigger island: old things of whoever camped there, and what the storm carried in. Only where the sea is led: the host tells the other PC.
    sealed class LegNooks
    {
        readonly LegSea sea; int laid; List<int> things; Vector3[] places;
        public LegNooks(LegSea s) { sea = s; }

        /// Call each frame after the cave's things are laid. False when there is nothing left to do.
        public bool Tick()
        {
            places ??= sea.Plan.Shape.Hidden(); things ??= Pick(sea.Leg.Voyage.StillLeft, LegCave.Here(sea), sea.Plan.Seed, places.Length);
            if (laid >= things.Count) return false;
            sea.Lay(things[laid], places[laid], Hash.Unit(Hash.Mix(sea.Plan.Seed, 0x4E00Cu + (uint)laid)) * 360f); laid++; return true;
        }

        /// By number, in the order of IslandShape.Hidden. In the camp an old thing first, if one is left; in the others what is worth most of what went down with her.
        internal static List<int> Pick(List<int> left, HashSet<int> here, uint seed, int most)
        {
            var got = new List<int>(); if (most <= 0) return got; int first = ItemCatalog.All.Count + ItemCatalog.Driftwood, from = (int)(Hash.Mix(seed, 0x4E00Bu) % (uint)ItemCatalog.Old.Length);
            // Never the rum: there is one jug in the world, and the hut may have it.
            for (int i = 0; i < ItemCatalog.Old.Length && got.Count == 0; i++) { int k = (from + i) % ItemCatalog.Old.Length; if (ItemCatalog.Old[k].Id != "rum" && !here.Contains(first + k)) got.Add(first + k); }
            foreach (var id in LegCave.Carried) { if (got.Count >= most) break; int n = ItemCatalog.All.FindIndex(d => d.Id == id); if (left.Contains(n) && !here.Contains(n)) got.Add(n); }
            return got;
        }
    }
}
