using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// What still lies about in the old hut at the cove: two or three worn things, never food. By the seed, and of what this crew hasn't got.
    /// Only the host's PC, or a lone captain's, asks; the other is told, as with what is washed up.
    /// </summary>
    public static class HutFinds
    {
        /// Number: ItemCatalog.Numbered. At: in the island's own space, the middle of its underside.
        public struct Find { public int Number; public Vector3 At; public float Yaw; }

        // Which places suit what, a bit each, in the order of IslandShape.HutFinds: shelf, by the beam, sea chest.
        static int Fits(string id) => id == "rope" ? 2 : id == "blanket" ? 6 : id == "rum" ? 5 : 3;

        /// had: ids aboard, washed up, afloat or in the chest in the meadow.
        public static List<Find> Pick(IslandShape s, uint seed, ICollection<string> had)
        {
            var l = new List<Find>(); int hut = -1; for (int i = 0; i < s.Spots.Count; i++) if (s.Spots[i].Kind == SpotKind.OldHut) hut = i; if (hut < 0) return l;
            var foot = s.Spots[hut].At; var r = new Rng(Hash.Mix(seed, 0x4077u)); int want = r.Chance(0.55f) ? 3 : 2, first = ItemCatalog.All.Count + ItemCatalog.Driftwood;
            var order = new List<int>(); for (int i = 0; i < ItemCatalog.Old.Length; i++) order.Add(i); for (int i = order.Count - 1; i > 0; i--) { int k = r.Range(0, i + 1); int t = order[i]; order[i] = order[k]; order[k] = t; }
            // Rum only now and then, and only one jug in the world: what is left in it is counted once.
            bool rum = !had.Contains("rum") && r.Chance(0.35f); int used = 0;
            for (int go = 0; go < 2 && l.Count < want; go++)
                foreach (int n in order)
                {
                    var id = ItemCatalog.Old[n].Id; if (l.Count >= want || id == "rum" && !rum || had.Contains(id) != (go == 1) || l.Exists(f => f.Number == first + n)) continue;
                    if (go == 1 && l.Count > 0) break; // somebody who has everything still finds one thing
                    for (int p = 0; p < IslandShape.HutFinds.Length; p++)
                        if ((Fits(id) >> p & 1) != 0 && (used >> p & 1) == 0) { used |= 1 << p; l.Add(new Find { Number = first + n, At = foot + IslandShape.HutFinds[p], Yaw = p == 0 ? r.Range(-8f, 8f) : p == 2 ? 90f : r.Range(0f, 360f) }); break; }
                }
            return l;
        }
    }
}
