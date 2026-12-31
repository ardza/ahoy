// The engine's number types in managed code, since the real ones call into the engine. Left handed; Euler turns applied Z, X, Y.
using System;
namespace UnityEngine
{
    public struct Vector2
    {
        public void Normalize() { float m = MathF.Sqrt(x * x + y * y); if (m > 1e-5f) { x /= m; y /= m; } else x = y = 0f; }
        public float x, y; public Vector2(float a, float b) { x = a; y = b; }
        public static Vector2 zero => default; public static Vector2 one => new Vector2(1, 1); public static Vector2 up => new Vector2(0, 1); public static Vector2 down => new Vector2(0, -1);
        public float sqrMagnitude => x * x + y * y; public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static float Angle(Vector2 a, Vector2 b) => Vector3.Angle(new Vector3(a.x, a.y, 0), new Vector3(b.x, b.y, 0));
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector2 ClampMagnitude(Vector2 v, float m) => v.magnitude > m ? v.normalized * m : v;
        public static Vector2 SmoothDamp(Vector2 a, Vector2 b, ref Vector2 v, float s, float max, float dt) => new Vector2(Mathf.SmoothDamp(a.x, b.x, ref v.x, s, max, dt), Mathf.SmoothDamp(a.y, b.y, ref v.y, s, max, dt));
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y); public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y); public static Vector2 operator *(Vector2 a, float k) => new Vector2(a.x * k, a.y * k);
        public static Vector2 operator *(float k, Vector2 a) => a * k; public static Vector2 operator /(Vector2 a, float k) => new Vector2(a.x / k, a.y / k);
        public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-10f; public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public override bool Equals(object o) => o is Vector2 v && x.Equals(v.x) && y.Equals(v.y); public override int GetHashCode() => HashCode.Combine(x, y);
    }
    public struct Vector2Int { public int x, y; public Vector2Int(int a, int b) { x = a; y = b; } }
    public struct Vector4 { public float x, y, z, w; public Vector4(float a, float b, float c, float d) { x = a; y = b; z = c; w = d; } }
    public struct Vector3
    {
        public float x, y, z; public Vector3(float a, float b) { x = a; y = b; z = 0; } public Vector3(float a, float b, float c) { x = a; y = b; z = c; }
        public static Vector3 zero => default; public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 back => new Vector3(0, 0, -1); public static Vector3 right => new Vector3(1, 0, 0); public static Vector3 left => new Vector3(-1, 0, 0);
        public float sqrMagnitude => x * x + y * y + z * z; public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public void Normalize() => this = normalized;
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static float Angle(Vector3 a, Vector3 b) => MathF.Acos(Mathf.Clamp(Dot(a.normalized, b.normalized), -1, 1)) * Mathf.Rad2Deg;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t) => Lerp(a, b, t).normalized * Mathf.Lerp(a.magnitude, b.magnitude, t);
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float d) { var v = b - a; float m = v.magnitude; return m <= d || m == 0 ? b : a + v / m * d; }
        public static Vector3 ClampMagnitude(Vector3 v, float m) => v.magnitude > m ? v.normalized * m : v;
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) => v - n * (Dot(v, n) / Dot(n, n));
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z); public static Vector3 operator *(Vector3 a, float k) => new Vector3(a.x * k, a.y * k, a.z * k);
        public static Vector3 operator *(float k, Vector3 a) => a * k; public static Vector3 operator /(Vector3 a, float k) => new Vector3(a.x / k, a.y / k, a.z / k);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f; public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public override bool Equals(object o) => o is Vector3 v && x.Equals(v.x) && y.Equals(v.y) && z.Equals(v.z); public override int GetHashCode() => HashCode.Combine(x, y, z);
        public override string ToString() => $"({x:0.00}, {y:0.00}, {z:0.00})";
    }
    public struct Quaternion
    {
        public float x, y, z, w; public Quaternion(float a, float b, float c, float d) { x = a; y = b; z = c; w = d; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public Quaternion normalized { get { float m = MathF.Sqrt(Dot(this, this)); return m > 1e-6f ? new Quaternion(x / m, y / m, z / m, w / m) : identity; } }
        public static float Dot(Quaternion a, Quaternion b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
        public static Quaternion AngleAxis(float deg, Vector3 axis) { axis = axis.normalized; float h = deg * Mathf.Deg2Rad * 0.5f, s = MathF.Sin(h); return new Quaternion(axis.x * s, axis.y * s, axis.z * s, MathF.Cos(h)); }
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static Quaternion Euler(Vector3 e) => Euler(e.x, e.y, e.z);
        public Vector3 eulerAngles
        {
            get
            {
                var f = this * Vector3.forward; var u = this * Vector3.up; float yaw = MathF.Atan2(f.x, f.z), pitch = MathF.Asin(Mathf.Clamp(-f.y, -1, 1));
                var flat = Euler(pitch * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, 0f); float roll = MathF.Atan2(-Vector3.Dot(u, flat * Vector3.right), Vector3.Dot(u, flat * Vector3.up));
                return new Vector3(Mathf.Repeat(pitch * Mathf.Rad2Deg, 360f), Mathf.Repeat(yaw * Mathf.Rad2Deg, 360f), Mathf.Repeat(roll * Mathf.Rad2Deg, 360f));
            }
        }
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static float Angle(Quaternion a, Quaternion b) => 2f * MathF.Acos(MathF.Min(1f, MathF.Abs(Dot(a, b)))) * Mathf.Rad2Deg;
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
        {
            t = Mathf.Clamp01(t); float d = Dot(a, b); if (d < 0) { b = new Quaternion(-b.x, -b.y, -b.z, -b.w); d = -d; }
            float p = 1 - t, q = t; if (d < 0.9995f) { float h = MathF.Acos(d), s = MathF.Sin(h); p = MathF.Sin(p * h) / s; q = MathF.Sin(q * h) / s; }
            return new Quaternion(a.x * p + b.x * q, a.y * p + b.y * q, a.z * p + b.z * q, a.w * p + b.w * q).normalized;
        }
        public static Quaternion Lerp(Quaternion a, Quaternion b, float t) => Slerp(a, b, t);
        public static Quaternion FromToRotation(Vector3 a, Vector3 b)
        {
            a = a.normalized; b = b.normalized; float d = Vector3.Dot(a, b); if (d < -0.99999f) return AngleAxis(180f, MathF.Abs(a.x) < 0.9f ? Vector3.Cross(a, Vector3.right) : Vector3.Cross(a, Vector3.up));
            var c = Vector3.Cross(a, b); return new Quaternion(c.x, c.y, c.z, 1 + d).normalized;
        }
        public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up);
        public static Quaternion LookRotation(Vector3 f, Vector3 up)
        {
            f = f.normalized; if (f == Vector3.zero) return identity;
            var q = Euler(MathF.Asin(Mathf.Clamp(-f.y, -1, 1)) * Mathf.Rad2Deg, MathF.Atan2(f.x, f.z) * Mathf.Rad2Deg, 0f);
            float roll = MathF.Atan2(-Vector3.Dot(up, q * Vector3.right), Vector3.Dot(up, q * Vector3.up)); return q * AngleAxis(roll * Mathf.Rad2Deg, Vector3.forward);
        }
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); var t = 2f * Vector3.Cross(u, v); return v + q.w * t + Vector3.Cross(u, t); }
    }
    public static class Mathf
    {
        public const float PI = MathF.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI, Infinity = float.PositiveInfinity, Epsilon = 1e-45f;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v; public static float Clamp01(float v) => Clamp(v, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t; public static float InverseLerp(float a, float b, float v) => a == b ? 0 : Clamp01((v - a) / (b - a));
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3 - 2 * t); return a + (b - a) * t; }
        public static float MoveTowards(float a, float b, float d) => MathF.Abs(b - a) <= d ? b : a + (b > a ? d : -d);
        public static float SmoothDamp(float a, float b, ref float v, float s, float max, float dt)
        {
            s = MathF.Max(0.0001f, s); float o = 2f / s, x = o * dt, e = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x), c = a - b, to = b; c = Clamp(c, -max * s, max * s); b = a - c;
            float t = (v + o * c) * dt; v = (v - o * t) * e; float r = b + (c + t) * e; if (to - a > 0f == r > to) { r = to; v = dt > 0 ? (r - to) / dt : 0f; } return r;
        }
        public static float Repeat(float t, float l) => Clamp(t - MathF.Floor(t / l) * l, 0, l); public static float PingPong(float t, float l) { t = Repeat(t, l * 2); return l - MathF.Abs(t - l); }
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360); return d > 180 ? d - 360 : d; } public static float LerpAngle(float a, float b, float t) => a + DeltaAngle(a, b) * Clamp01(t); public static float MoveTowardsAngle(float a, float b, float d) => MoveTowards(a, a + DeltaAngle(a, b), d);
        public static float Pow(float a, float b) => MathF.Pow(a, b); public static float Exp(float a) => MathF.Exp(a); public static float Log(float a) => MathF.Log(a); public static float Sin(float a) => MathF.Sin(a); public static float Cos(float a) => MathF.Cos(a); public static float Tan(float a) => MathF.Tan(a);
        public static float Asin(float a) => MathF.Asin(a); public static float Acos(float a) => MathF.Acos(a); public static float Atan(float a) => MathF.Atan(a); public static float Atan2(float a, float b) => MathF.Atan2(a, b); public static float Sqrt(float a) => MathF.Sqrt(a);
        public static float Abs(float a) => MathF.Abs(a); public static int Abs(int a) => Math.Abs(a); public static float Sign(float a) => a >= 0 ? 1 : -1; public static float Min(float a, float b) => a < b ? a : b; public static float Max(float a, float b) => a > b ? a : b; public static int Min(int a, int b) => a < b ? a : b; public static int Max(int a, int b) => a > b ? a : b;
        public static float Min(params float[] a) { float m = a[0]; foreach (float v in a) m = MathF.Min(m, v); return m; } public static float Max(params float[] a) { float m = a[0]; foreach (float v in a) m = MathF.Max(m, v); return m; }
        public static float Floor(float a) => MathF.Floor(a); public static float Ceil(float a) => MathF.Ceiling(a); public static float Round(float a) => MathF.Round(a); public static int RoundToInt(float a) => (int)MathF.Round(a); public static int CeilToInt(float a) => (int)MathF.Ceiling(a); public static int FloorToInt(float a) => (int)MathF.Floor(a);
        public static bool Approximately(float a, float b) => Abs(a - b) < 1e-6f; public static float PerlinNoise(float x, float y) => 0.5f + 0.5f * MathF.Sin(x * 3.1f + y * 5.3f);
    }
    public struct Rect
    {
        public float xMin, yMin, xMax, yMax; public Rect(float x, float y, float w, float h) { xMin = x; yMin = y; xMax = x + w; yMax = y + h; }
        public float width => xMax - xMin; public float height => yMax - yMin; public Vector2 center => new Vector2((xMin + xMax) / 2, (yMin + yMax) / 2); public Vector2 size => new Vector2(width, height); public Vector2 min => new Vector2(xMin, yMin); public Vector2 max => new Vector2(xMax, yMax);
        public bool Contains(Vector2 p) => p.x >= xMin && p.x < xMax && p.y >= yMin && p.y < yMax; public static Rect MinMaxRect(float a, float b, float c, float d) => new Rect { xMin = a, yMin = b, xMax = c, yMax = d };
    }
    public struct Bounds { public Vector3 center, size; public Bounds(Vector3 c, Vector3 s) { center = c; size = s; } public Vector3 ClosestPoint(Vector3 p) => new Vector3(Mathf.Clamp(p.x, center.x - size.x * 0.5f, center.x + size.x * 0.5f), Mathf.Clamp(p.y, center.y - size.y * 0.5f, center.y + size.y * 0.5f), Mathf.Clamp(p.z, center.z - size.z * 0.5f, center.z + size.z * 0.5f)); }
    public struct Color
    {
        public float r, g, b, a; public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; } public static Color white => new Color(1, 1, 1); public static Color black => new Color(0, 0, 0);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); } public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k);
    }
    public static class ColorUtility { public static bool TryParseHtmlString(string s, out Color c) { int v = Convert.ToInt32(s.Substring(1), 16); c = new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f); return true; } }
    public static class Random
    {
        static readonly System.Random R = new System.Random(int.TryParse(System.Environment.GetEnvironmentVariable("LUCK") ?? "", out int l) ? l : 1); public static float value => (float)R.NextDouble(); public static float Range(float a, float b) => a + (b - a) * value; public static int Range(int a, int b) => R.Next(a, b);
        public static Vector3 insideUnitSphere { get { for (;;) { var v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)); if (v.sqrMagnitude <= 1) return v; } } } public static Vector3 onUnitSphere => insideUnitSphere.normalized; public static Vector2 insideUnitCircle { get { var v = insideUnitSphere; return new Vector2(v.x, v.y); } } public static Quaternion rotation => Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), 0f);
    }
}
