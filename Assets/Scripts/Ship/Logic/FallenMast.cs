using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Where the mast ends up: butt beside its stump, out through the gangway gap, tip afloat just short of the raft.
    /// Distances run along the mast from the butt.
    /// </summary>
    public static class FallenMast
    {
        public const float Length = 10.4f, Radius = 0.34f, ButtGap = 0.45f;
        /// Where the line crosses the ship's side: through the gangway's aft part, leaving room to pass and shove.
        public const float CrossZ = -0.12f;
        /// The walkway is a low bank rather than a round log, so you can run over it from either side.
        public const float DeckPart = 4.6f, DeckHalf = 1.15f, OuterHalf = 0.6f, TopHalf = 0.32f, ButtRamp = 0.8f;
        public const float MaxLift = 36f;

        public static Vector3 Along
        {
            get
            {
                var m = ShipLayout.MastBase;
                return new Vector3(-ShipLayout.DeckHalfWidth - m.x, 0f, CrossZ - m.z).normalized;
            }
        }

        public static Vector3 Butt => ShipLayout.MastBase + Along * ButtGap + new Vector3(0f, Radius, 0f);

        public static Vector3 PointAt(float s, float liftDegrees)
        {
            float r = liftDegrees * Mathf.Deg2Rad;
            return Butt + Along * (s * Mathf.Cos(r)) + new Vector3(0f, s * Mathf.Sin(r), 0f);
        }

        /// The lift that floats the tip on the sea. Never below level: the deck edge holds it up.
        public static float LiftFor(float seaHeightAtTip) =>
            Mathf.Clamp(Mathf.Atan2(seaHeightAtTip + 0.1f - Radius, Length) * Mathf.Rad2Deg, 0f, MaxLift);

        /// Distance along (s) and to the side of the mast on the plan.
        public static void Locate(float x, float z, float liftDegrees, out float s, out float side)
        {
            var a = Along;
            var b = Butt;
            float dx = x - b.x, dz = z - b.z;
            s = (dx * a.x + dz * a.z) / Mathf.Cos(liftDegrees * Mathf.Deg2Rad);
            side = dx * a.z - dz * a.x;
        }

        /// Height of the walkway at a spot, or negative infinity if the mast isn't there.
        public static float TopAt(float x, float z, float liftDegrees)
        {
            Locate(x, z, liftDegrees, out float s, out float side);
            side = Mathf.Abs(side);
            float half = s < DeckPart ? DeckHalf : OuterHalf;
            if (s < 0f || s > Length || side > half) return float.NegativeInfinity;
            float h = side <= TopHalf ? 1f : 1f - (side - TopHalf) / (half - TopHalf);
            if (s < ButtRamp) h = Mathf.Min(h, s / ButtRamp);
            return PointAt(s, liftDegrees).y - Radius + 2f * Radius * h;
        }
    }
}
