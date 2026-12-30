// Something to stand on: the height of the ground and the raft's boards, and a captain-sized body that moves over them.
using System;
using Ahoy;
using Ahoy.AtSea;
namespace UnityEngine
{
    public static class Ground
    {
        /// A square block three metres across, its top at y.
        public static float Floor = -200f;
        /// Nothing to bump into sideways, for whoever asks.
        public static bool Open;
        public static Vector3 Block = new Vector3(0f, -200f, 0f);
        /// Something solid overhead, above the same square as the block: how high its underside is.
        public static float Roof = 1000f; public static bool Under(float x, float z) => Mathf.Abs(x - Block.x) < 1.5f && Mathf.Abs(z - Block.z) < 1.5f;
        public static Collider Land, Boards; const float Thick = 0.32f;
        /// The top of whatever is highest at x, z.
        public static float At(float x, float z, out Collider what)
        {
            what = Land; float h = -100f; var sea = LegSea.Current;
            if (sea != null) { var l = sea.Island.transform.InverseTransformPoint(new Vector3(x, 0f, z)); if (l.x * l.x + l.z * l.z < 90f * 90f) h = sea.Plan.Shape.Height(l.x, l.z); }
            if (h < Floor) h = Floor; if (Mathf.Abs(x - Block.x) < 1.5f && Mathf.Abs(z - Block.z) < 1.5f && h < Block.y) h = Block.y; float b = Top(x, z); if (b > h) { h = b; what = Boards; } return h;
        }
        static float Top(float x, float z)
        {
            var r = Raft.Current; if (r == null) return -100f; var t = r.transform; var l = t.InverseTransformPoint(new Vector3(x, t.position.y, z));
            return Mathf.Abs(l.x) > ShipLayout.RaftSize.x * 0.5f || Mathf.Abs(l.z) > ShipLayout.RaftSize.y * 0.5f ? -100f : t.TransformPoint(new Vector3(l.x, 0f, l.z)).y;
        }
        /// Where the middle of a ball this size comes to rest if lowered here.
        public static float Rest(Vector3 p, float r, out Vector3 touch, out Collider what)
        {
            float best = -1000f; touch = p; what = null;
            for (int ring = 0; ring <= 4; ring++) for (int i = 0; i < (ring == 0 ? 1 : 12); i++)
                {
                    float d = r * ring / 4f * 0.995f, a = i * MathF.PI / 6f, x = p.x + d * MathF.Sin(a), z = p.z + d * MathF.Cos(a), h = At(x, z, out var c), y = h + MathF.Sqrt(MathF.Max(0f, r * r - d * d));
                    if (y > best) { best = y; touch = new Vector3(x, h, z); what = c; }
                }
            return best;
        }
    }

    public static partial class Physics
    {
        /// What can be used out there says so without a collider.
        public static int OverlapSphereNonAlloc(Vector3 p, float r, Collider[] h, int m, QueryTriggerInteraction q) => 0;
        public static int RaycastNonAlloc(Vector3 a, Vector3 d, RaycastHit[] h, float l, int m, QueryTriggerInteraction q)
        {
            for (float t = 0.02f; t <= l; t += 0.02f)
            {
                var p = a + d * t; if (p.y > Ground.Roof && p.y < Ground.Roof + 0.5f && a.y < Ground.Roof && Ground.Under(p.x, p.z)) { h[0] = new RaycastHit { distance = t, point = p, normal = Vector3.down, collider = Ground.Land }; return 1; }
                float y = Ground.At(p.x, p.z, out var c); if (p.y > y || c == Ground.Boards && p.y < y - 0.32f) continue;
                const float e = 0.06f; var n = new Vector3(Ground.At(p.x - e, p.z, out _) - Ground.At(p.x + e, p.z, out _), 2f * e, Ground.At(p.x, p.z - e, out _) - Ground.At(p.x, p.z + e, out _)).normalized;
                if (d.y < -0.99f) { t = a.y - y; p.y = y; } h[0] = new RaycastHit { distance = MathF.Max(t, 0.0001f), point = p, normal = n, collider = c }; return 1;
            }
            return 0;
        }
        public static int SphereCastNonAlloc(Vector3 a, float r, Vector3 d, RaycastHit[] h, float l, int m, QueryTriggerInteraction q)
        {
            if (d.y > -0.99f) { if (Ground.Open) return 0; throw new Exception("only downwards"); } float rest = Ground.Rest(a, r, out var touch, out var c), t = a.y - rest; if (t > l || t <= 0f) return 0;
            h[0] = new RaycastHit { distance = t, point = touch, normal = (new Vector3(a.x, rest, a.z) - touch).normalized, collider = c }; return 1;
        }
        public static int OverlapCapsuleNonAlloc(Vector3 a, Vector3 b, float r, Collider[] h, int m, QueryTriggerInteraction q) { if (b.y + r > Ground.Roof && a.y < Ground.Roof && Ground.Under(a.x, a.z)) { h[0] = Ground.Land; return 1; } if (Ground.Rest(a, r, out _, out var c) <= a.y + 0.01f) return 0; h[0] = c; return 1; }
    }

    [Flags] public enum CollisionFlags { None = 0, Sides = 1, Above = 2, Below = 4 }
    public sealed class CharacterController : Collider
    {
        public float height, radius, skinWidth, minMoveDistance, stepOffset, slopeLimit; public Vector3 center; public bool isGrounded;
        float Support(Vector3 p) => Ground.Rest(p, radius, out _, out _) - radius;
        public CollisionFlags Move(Vector3 d)
        {
            if (!enabled) throw new Exception("moved while switched off"); var f = CollisionFlags.None; var p = transform.position; float far = MathF.Sqrt(d.x * d.x + d.z * d.z); int n = Math.Max(1, (int)MathF.Ceiling(far / 0.03f));
            for (int i = 0; i < n; i++)
            {
                var s = new Vector3(d.x / n, 0f, d.z / n);
                if (!Go(ref p, s)) { f |= CollisionFlags.Sides; if (!Go(ref p, new Vector3(s.x, 0f, 0f))) Go(ref p, new Vector3(0f, 0f, s.z)); }
            }
            p.y += d.y; float up = Support(p); isGrounded = p.y <= up + 0.001f; if (p.y < up) { p.y = up; f |= CollisionFlags.Below; }
            transform.position = p; return f;
        }
        bool Go(ref Vector3 p, Vector3 s) { var q = p + s; float up = Support(q); if (up - q.y > stepOffset) return false;
            // Steeper than it may climb, and for longer than a step is high.
            float far = MathF.Sqrt(s.x * s.x + s.z * s.z); if (far > 1e-5f && up > p.y + 1e-4f) { var on = p + s * (0.3f / far); if (Support(p + s * (0.1f / far)) - Support(p) > 0.1f * MathF.Tan(slopeLimit * MathF.PI / 180f) && Support(on) - Support(p) > MathF.Max(stepOffset, 0.3f * MathF.Tan(slopeLimit * MathF.PI / 180f))) return false; }
            if (up > q.y) q.y = up; p = q; return true; }
    }
}
