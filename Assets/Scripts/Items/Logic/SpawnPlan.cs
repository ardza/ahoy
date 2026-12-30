using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Decides where things are this run. Most things keep to their own zone and visit every place there before
    /// repeating one; up to a quarter of them turn up next door instead. Remembers across restarts.
    /// </summary>
    public sealed class SpawnPlan
    {
        public struct Place { public ItemDef Item; public Zone Zone; public Vector3 Point; public float Yaw; public int Index; }

        /// Zones whose things may change places: next door, or up or down a deck.
        static readonly (Zone, Zone)[] NextDoor =
            { (Zone.Berth, Zone.Hold), (Zone.Hold, Zone.Store), (Zone.Galley, Zone.Berth), (Zone.Store, Zone.Stern), (Zone.Mast, Zone.Stern) };
        /// At most this many pairs a run.
        const int Swaps = 3;

        readonly System.Random _rng;
        readonly Dictionary<string, List<int>> _unvisited = new Dictionary<string, List<int>>();
        readonly Dictionary<string, int> _last = new Dictionary<string, int>();

        public SpawnPlan(int seed) { _rng = new System.Random(seed); }

        /// These are always where people expect them.
        public static bool StaysPut(ItemDef d) => d.Id == "rope" || d.Id == "pillow" || d.Id == "docbag" || d.Id == "shovel" || d.Size == ItemSize.Heavy || Long(d) > 1.6f;

        public List<Place> Next(IReadOnlyList<ItemDef> items)
        {
            var result = new List<Place>(items.Count);
            var taken = new HashSet<int>();
            var order = new List<ItemDef>(items);
            for (int i = order.Count - 1; i > 0; i--) { int j = _rng.Next(i + 1); var t = order[i]; order[i] = order[j]; order[j] = t; }
            var away = Swap(order);
            // Longest first: it is the hardest to seat. And bulky before small, so it gets the far corners.
            order.Sort((a, b) => a.Hands != b.Hands ? b.Hands.CompareTo(a.Hands) : Long(b).CompareTo(Long(a)));

            foreach (var item in order)
            {
                if (item.Id == "bell")
                {
                    result.Add(new Place { Item = item, Zone = item.Zone, Point = ShipLayout.BellSpot, Yaw = 0f, Index = -1 });
                    continue;
                }
                bool home = !away.TryGetValue(item.Id, out var zone);
                if (home) zone = item.Zone;
                var points = ShipLayout.SpawnPoints(zone);
                int pick = home ? AtHome(item, points, taken) : AnyFree(item, zone, points, taken);
                if (pick < 0) continue; // more items than places: leave it out rather than stack it
                result.Add(new Place { Item = item, Zone = zone, Point = Settle(item, zone, points[pick]), Yaw = YawFor(item), Index = pick });
            }
            return result;
        }

        /// One to three pairs of the same size change places, so every zone still holds as much as before.
        Dictionary<string, Zone> Swap(List<ItemDef> items)
        {
            var away = new Dictionary<string, Zone>();
            int want = 1 + _rng.Next(Swaps);
            for (int tries = 0, done = 0; tries < 12 && done < want; tries++)
            {
                var (one, two) = NextDoor[_rng.Next(NextDoor.Length)];
                foreach (var a in items)
                {
                    if (a.Zone != one || StaysPut(a) || away.ContainsKey(a.Id)) continue;
                    var b = items.Find(d => d.Zone == two && !StaysPut(d) && !away.ContainsKey(d.Id) && (d.Hands == 2) == (a.Hands == 2));
                    if (b == null) continue;
                    away[a.Id] = two;
                    away[b.Id] = one;
                    done++;
                    break;
                }
            }
            return away;
        }

        /// Seconds to untie something of this size: what takes both hands is lashed down against the storm.
        public static float Knot(ItemSize s) => s == ItemSize.Heavy ? 1.4f : s == ItemSize.Big ? 0.9f : 0f;

        /// Small things can be anywhere in their zone. What takes both hands is always a proper carry away: the
        /// corners below, the back of the galley, the far end of the captain's quarters.
        public static bool Suits(ItemDef d, Zone zone, Vector3 p)
        {
            if (d.Hands < 2) return true;
            switch (zone)
            {
                case Zone.Hold: return p.z > 4.5f || p.z < -2f;
                case Zone.Galley: return p.z > 9.8f;
                case Zone.Stern: return p.z < -12.5f;
                case Zone.Deck: return p.x > 0f || p.z < -2.5f;
                case Zone.Store: return p.z > -7f && p.z < -5.8f; // not beside the bell, nor in the way to Oda
                default: return true;
            }
        }

        int AtHome(ItemDef item, Vector3[] points, HashSet<int> taken)
        {
            if (!_unvisited.TryGetValue(item.Id, out var bag)) _unvisited[item.Id] = bag = new List<int>();
            int pick = Draw(item, bag, taken);
            if (pick < 0)
            {
                bag.Clear();
                bool seen = _last.TryGetValue(item.Id, out int last);
                for (int i = 0; i < points.Length; i++) if ((!seen || i != last) && Suits(item, item.Zone, points[i])) bag.Add(i);
                pick = Draw(item, bag, taken);
            }
            if (pick < 0) pick = AnyFree(item, item.Zone, points, taken);
            if (pick >= 0) _last[item.Id] = pick;
            return pick;
        }

        int Draw(ItemDef item, List<int> bag, HashSet<int> taken)
        {
            int from = bag.Count > 0 ? _rng.Next(bag.Count) : 0;
            for (int n = 0; n < bag.Count; n++)
            {
                int k = (from + n) % bag.Count, i = bag[k];
                if (!taken.Add(Key(item.Zone, i))) continue;
                bag.RemoveAt(k);
                return i;
            }
            return -1;
        }

        int AnyFree(ItemDef item, Zone zone, Vector3[] points, HashSet<int> taken)
        {
            int from = _rng.Next(points.Length);
            for (int n = 0; n < points.Length * 2; n++)
            {
                int i = (from + n) % points.Length;
                if ((n >= points.Length || Suits(item, zone, points[i])) && taken.Add(Key(zone, i))) return i;
            }
            return -1;
        }

        /// Bulky things shuffle over a little where the furniture or the cannon is close by.
        static Vector3 Settle(ItemDef d, Zone zone, Vector3 p)
        {
            if (zone == Zone.Deck && Long(d) > 1.6f && p.x > 2.5f && p.z > 0f) p.z += p.z > CannonRun.From.z ? 0.24f : -0.24f;
            if (zone == Zone.Galley && d.Size == ItemSize.Big)
            {
                if (p.z < 8.5f) p.z -= 0.2f; // the stove and worktable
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
