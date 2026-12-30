// The few UnityEngine types the open sea's plain logic uses, so it runs outside Unity. Same meaning as the real ones.
using System;
namespace UnityEngine
{
    public struct Vector2
    {
        public static Vector2 ClampMagnitude(Vector2 v, float most) { float m = (float)System.Math.Sqrt(v.x * v.x + v.y * v.y); return m <= most ? v : new Vector2(v.x * most / m, v.y * most / m); }
        public float x, y;
        public Vector2(float a, float b) { x = a; y = b; }
        public static Vector2 zero => default;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static Vector2 operator *(Vector2 a, float s) => new Vector2(a.x * s, a.y * s);
        public static Vector2 operator *(float s, Vector2 a) => a * s;
        public static Vector2 operator /(Vector2 a, float s) => a * (1f / s);
        public float sqrMagnitude => x * x + y * y;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector2 normalized { get { var m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public override string ToString() => $"({x:0.0}, {y:0.0})";
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float a, float b, float c) { x = a; y = b; z = c; }
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 zero => default;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float s) => new Vector3(a.x * s, a.y * s, a.z * s);
        public static Vector3 operator *(float s, Vector3 a) => a * s;
        public static Vector3 operator /(Vector3 a, float s) => a * (1f / s);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public float sqrMagnitude => Dot(this, this);
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { var m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public override string ToString() => $"({x:0.0}, {y:0.0}, {z:0.0})";
    }
    public struct Vector4 { public float x, y, z, w; public Vector4(float a, float b, float c, float d) { x = a; y = b; z = c; w = d; } }
    public struct Color { public float r, g, b, a; public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public struct Rect { public float xMin, yMin, xMax, yMax; public static Rect MinMaxRect(float a, float b, float c, float d) => new Rect { xMin = a, yMin = b, xMax = c, yMax = d }; }
    public static class Mathf
    {
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); return a + (b - a) * (t * t * (3f - 2f * t)); }
        public static float Asin(float v) => System.MathF.Asin(v);
        public static float Repeat(float t, float l) { float r = t - (float)System.Math.Floor(t / l) * l; return r < 0f ? 0f : r > l ? l : r; }
        public static float Round(float v) => System.MathF.Round(v);
        public const float PI = MathF.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI, Infinity = float.PositiveInfinity;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float InverseLerp(float a, float b, float v) => a == b ? 0 : Clamp01((v - a) / (b - a));
        public static float MoveTowards(float a, float b, float d) => MathF.Abs(b - a) <= d ? b : a + MathF.Sign(b - a) * d;
        public static float Pow(float a, float b) => MathF.Pow(a, b);
        public static float Exp(float a) => MathF.Exp(a);
        public static float Sin(float a) => MathF.Sin(a);
        public static float Cos(float a) => MathF.Cos(a);
        public static float Acos(float a) => MathF.Acos(a);
        public static float Atan2(float a, float b) => MathF.Atan2(a, b);
        public static float Sqrt(float a) => MathF.Sqrt(a);
        public static float Abs(float a) => MathF.Abs(a);
        public static int Abs(int a) => Math.Abs(a);
        public static float Sign(float a) => a >= 0 ? 1 : -1;
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static int RoundToInt(float a) => (int)MathF.Round(a);
        public static int CeilToInt(float a) => (int)MathF.Ceiling(a);
        public static int FloorToInt(float a) => (int)MathF.Floor(a);
    }
    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string s, out Color c)
        {
            int v = Convert.ToInt32(s.Substring(1), 16);
            c = new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);
            return true;
        }
    }
}
namespace UnityEngine { public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } } }
