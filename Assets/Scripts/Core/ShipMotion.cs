using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// The sinking, as pure maths. The ship stays still at the origin so colliders and movement are solid.
    /// Everything outside it (sea, sky, gravity, light) is tilted instead, which looks identical.
    /// Tick is driven by RunDirector; everyone else only reads.
    /// </summary>
    public static class ShipMotion
    {
        /// Real-world up, seen from ship space.
        public static Vector3 WorldUp { get; private set; } = Vector3.up;
        /// Rotation taking world axes into ship space. Apply to sky, sea and sun.
        public static Quaternion WorldToShip { get; private set; } = Quaternion.identity;
        public static Vector3 Gravity => -WorldUp * GravityStrength;
        public const float GravityStrength = 18f;

        /// Signed distance from the ship origin to the mean sea plane along WorldUp. Negative = below deck.
        public static float SeaLevel { get; private set; } = SeaStart;
        /// Flood surface inside the hold (ship-space y at the origin; surface is perpendicular to WorldUp).
        public static float HoldWater { get; private set; } = ShipLayout.HoldFloorY - 0.3f;
        /// 0 calm .. 1 violent. For wind, rain, camera shake, music.
        public static float Violence { get; private set; }
        public static float Time { get; private set; }
        /// Current tilt from level in degrees.
        public static float TiltDegrees => Vector3.Angle(Vector3.up, WorldUp);

        public const float SeaStart = -2.6f;
        public const float SeaEnd = 0.35f;

        /// t = seconds since the countdown began (negative during the prelude).
        /// list: +1 rolls to starboard, -1 to port. trim: +1 bow goes down, -1 stern goes down.
        public static void Tick(float t, float list, float trim)
        {
            Time = t;
            float k = Mathf.Clamp01(t / RunClock.Length);
            Violence = Mathf.Lerp(0.35f, 1f, k);

            float heel = Mathf.Lerp(3f, 17f, k * k) * list;
            float pitch = Mathf.Lerp(1f, 19f, Mathf.Pow(k, 2.4f)) * trim;
            float amp = Mathf.Lerp(3.5f, 6.5f, k);
            heel += Mathf.Sin(t * 0.83f + 0.6f) * amp + Mathf.Sin(t * 1.71f) * amp * 0.25f;
            pitch += Mathf.Sin(t * 0.57f + 2f) * amp * 0.45f;
            foreach (var r in RunClock.BigRolls)
            {
                float d = (t - r) / 1.1f;
                heel += Mathf.Exp(-d * d) * 11f * list;
            }

            // The ship heeling by +heel to starboard is the world rotating the other way.
            var ship = Quaternion.Euler(pitch, 0f, -heel);
            WorldToShip = Quaternion.Inverse(ship);
            WorldUp = WorldToShip * Vector3.up;

            SeaLevel = Mathf.Lerp(SeaStart, SeaEnd, Mathf.Pow(k, 1.7f));
            HoldWater = Mathf.Lerp(ShipLayout.HoldFloorY - 0.3f, 0.1f, Mathf.InverseLerp(5f, 57f, t));
        }

        // ---- Sea surface. The ocean shader must use exactly these waves so things float where the water is drawn.
        // Each wave: direction (x,z), amplitude, wavelength, speed. World space, before tilting.
        public static readonly Vector4[] Waves =
        {
            new Vector4(0.80f, 0.60f, 0.55f, 23f),
            new Vector4(-0.35f, 0.94f, 0.34f, 13.5f),
            new Vector4(0.98f, -0.20f, 0.20f, 7.9f),
            new Vector4(-0.70f, -0.71f, 0.10f, 4.3f),
        };

        /// Height of the waves above mean level at a world-space (untilted) x,z.
        public static float WaveHeight(float x, float z, float time)
        {
            float h = 0f;
            foreach (var w in Waves)
            {
                float k = 2f * Mathf.PI / w.w;
                h += w.z * Mathf.Sin(k * (w.x * x + w.y * z) - Mathf.Sqrt(9.81f * k) * time);
            }
            return h * WaveScale;
        }

        /// Multiplies every wave's amplitude.
        public static float WaveScale => Mathf.Lerp(0.8f, 1.35f, Violence);

        public static Vector3 ShipToWorld(Vector3 p) => Quaternion.Inverse(WorldToShip) * p;
        public static Vector3 WorldToShipPoint(Vector3 p) => WorldToShip * p;

        /// The point on the sea surface directly above or below p. Both in ship space.
        public static Vector3 SeaPoint(Vector3 p)
        {
            var w = ShipToWorld(p);
            w.y = SeaLevel + WaveHeight(w.x, w.z, UnityEngine.Time.time);
            return WorldToShipPoint(w);
        }

        /// How far p is under the sea (positive = submerged). Ship space.
        public static float SeaDepth(Vector3 p)
        {
            var w = ShipToWorld(p);
            return SeaLevel + WaveHeight(w.x, w.z, UnityEngine.Time.time) - w.y;
        }

        /// How far p is under the flood water in the hold (positive = submerged). Only meaningful inside the hold.
        public static float HoldDepth(Vector3 p) => HoldWater - Vector3.Dot(p, WorldUp);

        public static bool InsideHold(Vector3 p) =>
            p.y < -0.2f && Mathf.Abs(p.x) < ShipLayout.HoldHalfWidth + 0.3f && p.z > ShipLayout.HoldAft - 0.3f && p.z < ShipLayout.HoldFore + 0.3f;
    }
}
