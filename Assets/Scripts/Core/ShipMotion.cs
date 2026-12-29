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
        /// The pull on loose things. In the menu's gale it stays that of the gentle rocking underneath, so nothing on deck shifts.
        public static Vector3 Gravity => (Gale > 0f ? -_steadyUp : -WorldUp) * GravityStrength;
        public const float GravityStrength = 18f;

        /// Signed distance from the ship origin to the mean sea plane along WorldUp. Negative = below deck.
        public static float SeaLevel { get; private set; } = -2.6f;
        /// Flood surface in the rooms below deck (ship-space y at the origin; surface is perpendicular to WorldUp).
        public static float HoldWater { get; private set; } = ShipLayout.HoldFloorY - 0.4f;
        /// 0 calm .. 1 violent. For wind, rain, camera shake, music.
        public static float Violence { get; private set; }
        public static float Time { get; private set; }
        /// Out on the open sea, with the ship gone: level, calm, and no water anywhere but the sea.
        public static bool AtSea { get; private set; }
        static float _swell;
        /// 0..1, for the picture behind the main menu and nothing else: huge seas, and the ship thrown about on them. RunDirector sets it.
        public static float Gale;
        static Vector3 _steadyUp = Vector3.up;
        /// The moment the waves are at. Alone it's the game's own time; two playing together move SeaLead so that theirs agree.
        public static float SeaTime => UnityEngine.Time.time + SeaLead;
        public static float SeaLead;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { SeaLead = 0f; AtSea = false; Gale = 0f; _steadyUp = Vector3.up; }
        /// Current tilt from level in degrees.
        public static float TiltDegrees => Vector3.Angle(Vector3.up, WorldUp);

        // The two water levels, as (seconds, height at the origin). With the bow going down, these are what drown each
        // place at the time docs/ship-v2.md gives it: low and forward first, high and aft last.
        static readonly Vector2[] SeaAt = { new Vector2(0f, -2.6f), new Vector2(18f, -2.25f), new Vector2(30f, -1.6f), new Vector2(36f, -0.98f), new Vector2(42f, -0.45f), new Vector2(50f, 0.35f), new Vector2(60f, 1.15f) };
        static readonly Vector2[] FloodAt = { new Vector2(0f, -3.2f), new Vector2(5f, -2.98f), new Vector2(14f, -2.68f), new Vector2(30f, -2.0f), new Vector2(38f, -1.58f), new Vector2(44f, -0.95f), new Vector2(52f, 0f), new Vector2(60f, 1.0f) };
        /// How much further the sea climbs after the minute. She goes on down, slowly at first, until nothing shows.
        const float SeaOver = 18f;

        /// A smooth line through the points, level beyond both ends.
        static float Along(Vector2[] p, float t)
        {
            int n = p.Length;
            if (t <= p[0].x) return p[0].y;
            if (t >= p[n - 1].x) return p[n - 1].y;
            int i = 0;
            while (t > p[i + 1].x) i++;
            float w = p[i + 1].x - p[i].x, u = (t - p[i].x) / w, u2 = u * u, u3 = u2 * u;
            return p[i].y * (2f * u3 - 3f * u2 + 1f) + p[i + 1].y * (3f * u2 - 2f * u3) + w * (Slope(p, i) * (u3 - 2f * u2 + u) + Slope(p, i + 1) * (u3 - u2));
        }

        static float Slope(Vector2[] p, int i)
        {
            float a = i > 0 ? (p[i].y - p[i - 1].y) / (p[i].x - p[i - 1].x) : 0f, b = i + 1 < p.Length ? (p[i + 1].y - p[i].y) / (p[i + 1].x - p[i].x) : a;
            return a + b > 0f ? 2f * a * b / (a + b) : 0f; // never overshoots a point
        }

        /// t = seconds since the countdown began (negative during the prelude).
        /// list: +1 rolls to starboard, -1 to port. trim: +1 bow goes down, -1 stern goes down.
        public static void Tick(float t, float list, float trim)
        {
            AtSea = false;
            Time = t;
            float k = Mathf.Clamp01(t / RunClock.Length);
            Violence = Mathf.Lerp(0.35f, 1f, k);

            float heel = Mathf.Lerp(3f, 14f, k * k) * list;
            float pitch = Mathf.Lerp(1f, 12f, Mathf.Pow(k, 2.2f)) * trim;
            float amp = Mathf.Lerp(3.5f, 6.5f, k);
            float late = Mathf.Max(0f, t - RunClock.Length);
            // Once she's under she stops rolling: with the sea so far above her, the raft would be swung about.
            amp *= Mathf.Lerp(1f, 0.06f, Mathf.SmoothStep(0f, 1f, late / 12f));
            heel += Mathf.Sin(t * 0.83f + 0.6f) * amp + Mathf.Sin(t * 1.71f) * amp * 0.25f;
            pitch += Mathf.Sin(t * 0.57f + 2f) * amp * 0.45f;
            foreach (var r in RunClock.BigRolls)
            {
                float d = (t - r) / 1.1f;
                heel += Mathf.Exp(-d * d) * 11f * list;
            }

            float lift = 0f;
            if (Gale > 0f)
            {
                _steadyUp = Quaternion.Inverse(Quaternion.Euler(pitch, 0f, -heel)) * Vector3.up;
                Violence = Mathf.Lerp(Violence, 1f, Gale);
                lift = Toss(ref heel, ref pitch);
            }

            // The ship heeling by +heel to starboard is the world rotating the other way.
            var ship = Quaternion.Euler(pitch, 0f, -heel);
            WorldToShip = Quaternion.Inverse(ship);
            WorldUp = WorldToShip * Vector3.up;

            SeaLevel = Along(SeaAt, t) + Mathf.Min(SeaOver, 0.07f * late + 0.05f * late * late);
            HoldWater = t > RunClock.Length ? Mathf.Max(Along(FloodAt, t), SeaLevel) : Along(FloodAt, t);
            if (Gale <= 0f) return;
            SeaLevel -= lift + 1.15f * Gale;
            HoldWater = -9f; // or it would slop about the rooms as she rolls
        }

        /// She climbs the two longest waves and drops off the back of them, with her own roll on top. Returns how far she is lifted.
        static float Toss(ref float heel, ref float pitch)
        {
            float t = SeaTime, lift = 0f, sx = 0f, sz = 0f;
            for (int i = 0; i < 2; i++)
            {
                var w = Waves[i];
                float k = 2f * Mathf.PI / w.w, a = w.z * WaveScale, at = -Mathf.Sqrt(9.81f * k) * t;
                // Shorter than the ship, a wave moves her less.
                float along = i == 0 ? 0.66f : 0.14f, across = i == 0 ? 0.42f : 0.30f;
                lift += a * Mathf.Sin(at) * along;
                sx += w.x * k * a * Mathf.Cos(at) * across;
                sz += w.y * k * a * Mathf.Cos(at) * along;
            }
            heel += Gale * (-Mathf.Atan(sx) * Mathf.Rad2Deg + 3.8f * Mathf.Sin(t * 0.93f) + 1.5f * Mathf.Sin(t * 2.1f + 1f));
            pitch += Gale * (-Mathf.Atan(sz) * Mathf.Rad2Deg + 3.0f * Mathf.Sin(t * 0.71f + 2f) - 1.5f);
            return lift * Gale;
        }

        /// Instead of Tick, once the raft is on its own. waves: how high they are, as a share of the drawn table.
        public static void OpenSea(float waves)
        {
            AtSea = true; _swell = waves; Time = -1f; Violence = 0f;
            WorldToShip = Quaternion.identity; WorldUp = Vector3.up; SeaLevel = 0f; HoldWater = -1000f;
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
        public static float WaveScale => AtSea ? _swell : Mathf.Lerp(Mathf.Lerp(0.8f, 1.35f, Violence), 1.9f, Gale);

        public static Vector3 ShipToWorld(Vector3 p) => Quaternion.Inverse(WorldToShip) * p;
        public static Vector3 WorldToShipPoint(Vector3 p) => WorldToShip * p;

        /// The point on the sea surface directly above or below p. Both in ship space.
        public static Vector3 SeaPoint(Vector3 p)
        {
            var w = ShipToWorld(p);
            w.y = SeaLevel + WaveHeight(w.x, w.z, SeaTime);
            return WorldToShipPoint(w);
        }

        /// How far p is under the sea (positive = submerged). Ship space.
        public static float SeaDepth(Vector3 p)
        {
            var w = ShipToWorld(p);
            return SeaLevel + WaveHeight(w.x, w.z, SeaTime) - w.y;
        }

        /// How far p is under the flood water below deck (positive = submerged). Only meaningful inside those rooms.
        public static float HoldDepth(Vector3 p) => HoldWater - Vector3.Dot(p, WorldUp);

        /// In any of the rooms below deck: berth, hold or store.
        public static bool InsideHold(Vector3 p) => p.y < -0.2f && ShipLayout.Below(p.x, p.z, 0.3f);
    }
}
