using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Decides where things are this run. Every item stays in its own zone and visits every place there before it
    /// repeats one, so no run feels like the last. Remembers across restarts.
    /// </summary>
    public sealed class SpawnPlan
    {
        public struct Place { public ItemDef Item; public Vector3 Point; public float Yaw; public int Index; }

        readonly System.Random _rng;
        readonly Dictionary<string, List<int>> _unvisited = new Dictionary<string, List<int>>();
        readonly Dictionary<string, int> _last = new Dictionary<string, int>();

        public SpawnPlan(int seed) { _rng = new System.Random(seed); }

        public List<Place> Next(IReadOnlyList<ItemDef> items)
        {
            var result = new List<Place>(items.Count);
            var taken = new HashSet<int>();
            // Longest first: it is the hardest to seat.
            var order = new List<ItemDef>(items);
            for (int i = order.Count - 1; i > 0; i--) { int j = _rng.Next(i + 1); var t = order[i]; order[i] = order[j]; order[j] = t; }
            order.Sort((a, b) => a.Hands != b.Hands ? b.Hands.CompareTo(a.Hands) : Long(b).CompareTo(Long(a))); // and bulky before small, so it gets the far corners

            foreach (var item in order)
            {
                if (item.Id == "bell")
                {
                    result.Add(new Place { Item = item, Point = ShipLayout.BellSpot, Yaw = 0f, Index = -1 });
                    continue;
                }
                var points = Spots(item);
                if (!_unvisited.TryGetValue(item.Id, out var bag)) _unvisited[item.Id] = bag = new List<int>();
                int pick = Draw(item, bag, points.Length, taken);
                if (pick < 0) { Refill(item, bag, points); pick = Draw(item, bag, points.Length, taken); }
                if (pick < 0) for (int i = 0; i < points.Length; i++) if (taken.Add(Key(item.Zone, i))) { pick = i; break; }
                if (pick < 0) continue; // more items than places: leave it out rather than stack it
                _last[item.Id] = pick;
                result.Add(new Place { Item = item, Point = Settle(item, points[pick]), Yaw = YawFor(item), Index = pick });
            }
            return result;
        }

        /// Where an item may turn up. Small things can be anywhere in their zone. What takes both hands is always a
        /// proper carry away: the far corners below, the back of the galley, the captain's end of the ship.
        /// Indices are the layout's own, with the quarterdeck's added after them.
        public static Vector3[] Spots(ItemDef d)
        {
            var all = ShipLayout.SpawnPoints(d.Zone);
            if (d.Zone != Zone.Stern) return all;
            var more = new Vector3[all.Length + Quarterdeck.Length];
            all.CopyTo(more, 0);
            Quarterdeck.CopyTo(more, all.Length);
            return more;
        }

        static readonly Vector3[] Quarterdeck = { new Vector3(-2.6f, ShipLayout.QuarterdeckY, -12f), new Vector3(2.4f, ShipLayout.QuarterdeckY, -12f) };

        public static bool Suits(ItemDef d, Vector3 p)
        {
            if (d.Hands < 2) return true;
            switch (d.Zone)
            {
                case Zone.Hold: return p.z > 4.5f || p.z < -3f;
                case Zone.Galley: return p.z > 10f;
                case Zone.Stern: return p.z < -8.5f;
                case Zone.Deck: return p.x > 0f || p.z < -3f;
                default: return true;
            }
        }

        int Draw(ItemDef item, List<int> bag, int count, HashSet<int> taken)
        {
            for (int tries = bag.Count; tries > 0; tries--)
            {
                int k = _rng.Next(bag.Count), i = bag[k];
                if (i >= count || taken.Contains(Key(item.Zone, i))) continue;
                bag.RemoveAt(k);
                taken.Add(Key(item.Zone, i));
                return i;
            }
            for (int k = 0; k < bag.Count; k++)
                if (bag[k] < count && taken.Add(Key(item.Zone, bag[k]))) { int i = bag[k]; bag.RemoveAt(k); return i; }
            return -1;
        }

        void Refill(ItemDef item, List<int> bag, Vector3[] points)
        {
            bag.Clear();
            bool seen = _last.TryGetValue(item.Id, out int last);
            for (int i = 0; i < points.Length; i++) if ((!seen || i != last) && Suits(item, points[i])) bag.Add(i);
        }

        /// Bulky things shuffle over a little where the furniture or the cannon is close by.
        static Vector3 Settle(ItemDef d, Vector3 p)
        {
            if (Long(d) > 2f && p.x > 2.5f && p.z > 0f && p.y == 0f) p.z += p.z > CannonRun.From.z ? 0.24f : -0.24f;
            if (d.Size == ItemSize.Big && p.z < ShipLayout.SternAft + 7f && p.x < -2.5f && p.z > -7.5f) p.x += 0.4f; // the wardrobe
            if (d.Size == ItemSize.Big && p.z > ShipLayout.DeckFore)
            {
                if (p.z < 8.5f) p.z -= 0.2f;                    // the stove and worktable
                else if (p.x > 1.5f) p.x -= 0.4f;
            }
            return p;
        }

        static int Key(Zone z, int i) => (int)z * 100 + i;
        static float Long(ItemDef d) => Mathf.Max(d.Bounds.x, d.Bounds.z);

        /// Things lie at a natural angle. Long ones lie fore and aft, clear of walls, stairs and stowed cargo.
        float YawFor(ItemDef d)
        {
            if (Long(d) > 0.8f) return (d.Bounds.x > d.Bounds.z ? 90f : 0f) + (float)(_rng.NextDouble() * 6.0 - 3.0);
            return (float)(_rng.NextDouble() * 80.0 - 40.0);
        }
    }
}
