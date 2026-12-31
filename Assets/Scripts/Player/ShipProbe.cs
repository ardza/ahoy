using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Questions the captain and camera ask about the ship around them: how deep the water is here, what is
    /// solid in that direction. Casts skip triggers, the captain, and anything being carried.
    /// </summary>
    public static class ShipProbe
    {
        static readonly RaycastHit[] Hits = new RaycastHit[48];
        static readonly Collider[] Overlaps = new Collider[48];

        /// The captain; their own colliders never count.
        public static Transform Self;
        /// How far inside a cave ashore somebody is, 0 .. 1, while there is one to be in.
        public static System.Func<Vector3, float> Cave;
        /// How much of the floor in there is sand, 0 .. 1.
        public static System.Func<Vector3, float> CaveSand;
        /// Bare rock under these feet: well inside a cave, and not on the sand by its pool.
        internal static bool OnRock(Vector3 feet) => ShipMotion.AtSea && Cave != null && Cave(feet) > 0.5f && !(CaveSand != null && CaveSand(feet) > 0.5f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Self = null; Cave = CaveSand = null; }

        // ------------------------------------------------------------------ water

        /// Inside the hull below the main deck, where the sea isn't.
        public static bool BelowDecks(Vector3 p)
        {
            if (p.y > -0.12f || p.y < ShipLayout.HoldFloorY - 0.6f || p.z < ShipLayout.SternAft - 0.1f || p.z > ShipLayout.BowTip) return false;
            // The hull narrows in two stages: gently past the galley, then sharply to the tip.
            float half = p.z < ShipLayout.GalleyFore
                ? Mathf.Lerp(ShipLayout.DeckHalfWidth + 0.05f, 2.6f, Mathf.InverseLerp(ShipLayout.DeckFore, ShipLayout.GalleyFore, p.z))
                : Mathf.Lerp(2.6f, 0.4f, Mathf.InverseLerp(ShipLayout.GalleyFore, ShipLayout.BowTip, p.z));
            return Mathf.Abs(p.x) < half;
        }

        static bool OverHold(Vector3 p) =>
            ShipLayout.Below(p.x, p.z, 0.3f);

        static bool OverHatch(Vector3 p) { var at = new Vector2(p.x, p.z); return ShipLayout.Hatch.Contains(at) || ShipLayout.AftHatch.Contains(at); }

        /// Swimming towards an opening between the rooms below deck whose top is under water: how far to one side its
        /// middle is. The way through is to duck under.
        public static bool Lintel(Vector3 p, Vector3 wish, out float side)
        {
            side = 0f;
            if (p.y > -1f) return false;
            float berth = (ShipLayout.HoldFore + ShipLayout.BerthAft) * 0.5f - p.z, store = (ShipLayout.StoreFore + ShipLayout.HoldAft) * 0.5f - p.z;
            bool first = Mathf.Abs(berth) < Mathf.Abs(store);
            float off = first ? berth : store, half = (first ? ShipLayout.BerthDoorWidth : ShipLayout.StoreDoorWidth) * 0.5f - 0.45f;
            if (Mathf.Abs(off) > 1.4f || Mathf.Abs(p.x) > half + 1.2f || Mathf.Abs(off) > 0.5f && off * wish.z <= 0.05f) return false;
            side = Mathf.Clamp(p.x, -half, half) - p.x;
            return true;
        }

        /// How far under water p is, whichever water applies there. Negative = dry.
        public static float Depth(Vector3 p)
        {
            if (BelowDecks(p)) return OverHold(p) ? ShipMotion.HoldDepth(p) : -10f;
            float d = ShipMotion.SeaDepth(p);
            // The flood brims over at the hatches.
            if (p.y < 0.3f && p.y > -1f && OverHatch(p)) d = Mathf.Max(d, ShipMotion.HoldDepth(p));
            return d;
        }

        // ------------------------------------------------------------------ rooms

        /// 0 in the open, 1 well inside the cabin, galley or hold. Eases across the doorway.
        public static float Indoors(Vector3 p)
        {
            if (ShipMotion.AtSea) return Cave != null ? Cave(p) : 0f; // the rooms went down with the ship
            if (p.y < -0.6f && OverHold(p))
            {
                // Under the open hatch there is headroom.
                return OverHatch(p) ? Mathf.InverseLerp(-0.6f, -2.4f, p.y) * 0.75f : 1f;
            }
            if (p.y > -0.3f && p.y < ShipLayout.ForedeckY - 0.4f)
            {
                float stern = Mathf.InverseLerp(ShipLayout.DeckAft + 0.3f, ShipLayout.DeckAft - 1f, p.z);
                float bow = Mathf.InverseLerp(ShipLayout.DeckFore - 0.3f, ShipLayout.DeckFore + 1f, p.z);
                return Mathf.Max(stern, bow);
            }
            return 0f;
        }

        // ------------------------------------------------------------------ casts

        static bool Counts(Collider c, bool looseToo)
        {
            if (c == null || c.isTrigger) return false;
            if (Self != null && c.transform.IsChildOf(Self)) return false;
            var body = c.attachedRigidbody;
            if (body == null || body.isKinematic && !Net.Duo.Carried(body)) return true;
            return looseToo;
        }

        /// Nearest solid thing. Loose things (barrels, items) only count if asked for.
        public static bool Sphere(Vector3 from, float radius, Vector3 dir, float distance, bool looseToo, out RaycastHit best)
        {
            best = default;
            if (distance <= 0f) return false;
            int n = Physics.SphereCastNonAlloc(from, radius, dir, Hits, distance, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            return Nearest(n, looseToo, out best);
        }

        public static bool Ray(Vector3 from, Vector3 dir, float distance, bool looseToo, out RaycastHit best)
        {
            best = default;
            if (distance <= 0f) return false;
            int n = Physics.RaycastNonAlloc(from, dir, Hits, distance, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            return Nearest(n, looseToo, out best);
        }

        static bool Nearest(int n, bool looseToo, out RaycastHit best)
        {
            best = default;
            bool found = false; float d = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = Hits[i];
                // A cast that starts inside something reports distance 0 and no useful point; skip it.
                if (h.distance <= 0f || h.distance >= d || !Counts(h.collider, looseToo)) continue;
                best = h; d = h.distance; found = true;
            }
            return found;
        }

        /// Something solid between two points, other than `except` and its children.
        public static bool Blocked(Vector3 a, Vector3 b, Transform except = null)
        {
            var d = b - a; float len = d.magnitude;
            if (len < 0.01f) return false;
            int n = Physics.RaycastNonAlloc(a, d / len, Hits, len, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (Counts(Hits[i].collider, false) && (except == null || !Hits[i].collider.transform.IsChildOf(except))) return true;
            return false;
        }

        /// Whether a standing captain fits with their feet at p.
        public static bool Fits(Vector3 feet, float radius, float height)
        {
            int n = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * (radius + 0.08f), feet + Vector3.up * (height - radius), radius * 0.9f, Overlaps, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Counts(Overlaps[i], false)) return false;
            return true;
        }
    }
}
