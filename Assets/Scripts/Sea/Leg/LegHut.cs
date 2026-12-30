using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// Puts what lies in the old hut there, one thing a frame. Only where the sea is led: the host tells the other PC.
    sealed class LegHut
    {
        readonly LegSea sea; List<HutFinds.Find> finds; int laid;
        public LegHut(LegSea s) { sea = s; }

        /// Call each frame once the ground is solid and it is known what washed up. False when there is nothing left to do.
        public bool Tick()
        {
            if (finds == null)
            {
                var had = new HashSet<string>(); foreach (var i in ItemSpawner.Live) if (i != null && i.Def != null && i.Aboard) had.Add(i.Def.Id);
                foreach (var a in sea.Leg.Shore.Washed) had.Add(ItemCatalog.Numbered(a.Number).Id);
                for (int i = 0; i < sea.State.PieceCount; i++) { int k = sea.State.Pieces[i].Kind - LegPlan.FirstItem; if (k >= 0) had.Add(ItemCatalog.All[k].Id); }
                if (sea.Leg.Voyage.InChest >= 0) had.Add(ItemCatalog.Numbered(sea.Leg.Voyage.InChest).Id);
                finds = HutFinds.Pick(sea.Plan.Shape, sea.Plan.Seed, had); return true;
            }
            if (laid >= finds.Count) return false;
            var f = finds[laid++]; var island = sea.Island.transform;
            ItemSpawner.Lie(ItemCatalog.Numbered(f.Number), island.TransformPoint(f.At), Vector3.up, island.eulerAngles.y + f.Yaw, out var pos, out var rot);
            if (ItemSpawner.Bring(f.Number, pos, rot, sea.transform) != null) Net.Duo.WashUp(f.Number, pos, rot);
            return true;
        }
    }
}
