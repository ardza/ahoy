using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// Repeatable chance. Built on whole-number hashing so the same seed gives the same world on every machine.
    /// Unity's own Random is never used here.
    /// </summary>
    public static class Hash
    {
        public static uint Mix(uint a, uint b)
        {
            unchecked
            {
                uint h = a * 0x9E3779B1u ^ (b + 0x7F4A7C15u) * 0x85EBCA77u;
                h ^= h >> 15; h *= 0xC2B2AE3Du; h ^= h >> 13; h *= 0x27D4EB2Fu; h ^= h >> 16;
                return h;
            }
        }
        public static uint Of(uint seed, int x, int y, uint salt = 0) => Mix(Mix(Mix(seed, unchecked((uint)x)), unchecked((uint)y)), salt);
        /// 0 to just under 1.
        public static float Unit(uint h) => (h >> 8) * (1f / 16777216f);
    }

    /// Small random stream whose whole state is one number, so it can be saved.
    public struct Rng
    {
        public uint State;
        public Rng(uint seed) { State = Hash.Mix(seed, 0xA5A5u); }
        public uint Next() { unchecked { State += 0x9E3779B9u; } return Hash.Mix(State, 0x51u); }
        public float Value => Hash.Unit(Next());
        public float Range(float a, float b) => a + (b - a) * Value;
        public int Range(int a, int b) => a + (int)(Value * (b - a));
        public bool Chance(float p) => Value < p;
        public float Sign => Value < 0.5f ? -1f : 1f;
    }

    public static class Noise
    {
        /// Smooth noise, about -1..1, one bump per unit.
        public static float Smooth(uint seed, float x, float y)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            float u = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f), v = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
            float a = Corner(seed, ix, iy, fx, fy), b = Corner(seed, ix + 1, iy, fx - 1f, fy);
            float c = Corner(seed, ix, iy + 1, fx, fy - 1f), d = Corner(seed, ix + 1, iy + 1, fx - 1f, fy - 1f);
            return (a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v) * 1.5f;
        }

        static float Corner(uint seed, int x, int y, float dx, float dy)
        {
            uint h = Hash.Of(seed, x, y);
            float gx = Hash.Unit(h) * 2f - 1f, gy = Hash.Unit(Hash.Mix(h, 7u)) * 2f - 1f;
            return gx * dx + gy * dy;
        }

        public static float Smooth(uint seed, float t) => Smooth(seed, t, 0.37f);
    }

    /// Headings are degrees, 0 = +Z, 90 = +X, like a Unity yaw. Chart points are (x, z).
    public static class Chart2
    {
        public static Vector2 Dir(float deg) { float r = deg * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(r), Mathf.Cos(r)); }
        public static float Heading(Vector2 v) => Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
        /// Shortest turn from a to b, -180..180.
        public static float Turn(float a, float b)
        {
            float d = (b - a) % 360f;
            return d > 180f ? d - 360f : d < -180f ? d + 360f : d;
        }
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static float Dist(Vector2 a, Vector2 b) { float x = a.x - b.x, y = a.y - b.y; return Mathf.Sqrt(x * x + y * y); }
        public static float Smooth01(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    }
}
