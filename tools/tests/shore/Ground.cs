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
        /// The body is stopped by how steep a face is, as Unity's is, not by how steep the way across it is: nobody zigzags up a cliff.
        public static bool Faces;
        public static Vector3 Block = new Vector3(0f, -200f, 0f);
        /// Something solid overhead, above the same square as the block: how high its underside is.
        public static float Roof = 1000f; public static bool Under(float x, float z) => Mathf.Abs(x - Block.x) < 1.5f && Mathf.Abs(z - Block.z) < 1.5f;
        public static Collider Land, Boards; const float Thick = 0.32f;
        /// Down in the island's cave, for whoever is there: its floor counts, and the hill over it doesn't. Its walls are as high as the hill.
        public static bool Below;
        /// The top of whatever is highest at x, z.
        public static float At(float x, float z, out Collider what)
        {
            what = Land; float h = -100f; var sea = LegSea.Current;
            if (Below && sea != null && sea.Plan.Shape.Under is CavePlan u) { var c = sea.Island.transform.InverseTransformPoint(new Vector3(x, 0f, z)); c.y = u.Floor(c.x, c.z); if (u.Holds(c)) return c.y; }
            if (sea != null) { var l = sea.Island.transform.InverseTransformPoint(new Vector3(x, 0f, z)); if (l.x * l.x + l.z * l.z < 122f * 122f) h = Mathf.Max(sea.Plan.Shape.Height(l.x, l.z), Stands(sea.Plan.Shape, l.x, l.z, 0f)); }
            if (h < Floor) h = Floor; if (Mathf.Abs(x - Block.x) < 1.5f && Mathf.Abs(z - Block.z) < 1.5f && h < Block.y) h = Block.y; float b = Top(x, z); if (b > h) { h = b; what = Boards; } return h;
        }
        // What stands on an island, as tall ground: walls and trunks (IslandShape.Corners), trees and rocks as thick as the game makes them, and the hut's floor.
        static IslandShape _of; static System.Collections.Generic.Dictionary<(int, int), System.Collections.Generic.List<Vector4>> _round; static Vector3 _hut;
        /// How high the top of it is here, or -100. room: counted as that much thicker.
        public static float Stands(IslandShape s, float x, float z, float room)
        {
            float h = -100f;
            if (_of != s)
            {
                _of = s; _round = new(); _hut = new Vector3(0f, -200f, 0f); foreach (var p in s.Spots) if (p.Kind == SpotKind.OldHut) _hut = p.At;
                foreach (var p in s.Props) { bool rock = IslandShape.Boulder(p.Name, out float thick, out float high); float t = rock ? thick * p.Scale : p.Name == "isle_palm" || p.Name == "isle_palm_bent" ? 0.3f * p.Scale : IslandShape.Post(p); if (t <= 0f) continue; var k = ((int)MathF.Floor(p.At.x / 4f), (int)MathF.Floor(p.At.z / 4f)); if (!_round.TryGetValue(k, out var l)) _round[k] = l = new(); l.Add(new Vector4(p.At.x, p.At.y + (rock ? high * p.Scale : 5f), p.At.z, t)); }
            }
            int cx = (int)MathF.Floor(x / 4f), cz = (int)MathF.Floor(z / 4f);
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (_round.TryGetValue((cx + i, cz + j), out var l)) foreach (var q in l) if ((q.x - x) * (q.x - x) + (q.z - z) * (q.z - z) < (q.w + room) * (q.w + room)) h = Mathf.Max(h, q.y);
            foreach (var b in s.Corners())
            {
                float a = b.Yaw * MathF.PI / 180f, c = MathF.Cos(a), n = MathF.Sin(a), dx = x - b.At.x, dz = z - b.At.z; if (Mathf.Abs(dx * c - dz * n) < b.Half.x + room && Mathf.Abs(dx * n + dz * c) < b.Half.z + room) h = Mathf.Max(h, b.At.y + b.Half.y);
            }
            if (room == 0f && Mathf.Abs(x - _hut.x) < IslandShape.HutFloor.x && Mathf.Abs(z - _hut.z) < IslandShape.HutFloor.z) h = Mathf.Max(h, _hut.y + 2f * IslandShape.HutFloor.y);
            return h;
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
        /// The same, and then felt for closely: how the ground lies under a ball is only right if it is known just where they touch.
        public static float Touch(Vector3 p, float r, out Vector3 touch, out Collider what)
        {
            float best = Rest(p, r, out touch, out what), bx = touch.x, bz = touch.z;
            for (float by = r * 0.13f; by > r * 0.004f; by *= 0.5f) for (int i = 0; i < 8; i++)
                {
                    float x = bx + by * MathF.Sin(i * 0.7854f), z = bz + by * MathF.Cos(i * 0.7854f), d2 = (x - p.x) * (x - p.x) + (z - p.z) * (z - p.z); if (d2 > r * r * 0.99f) continue;
                    float h = At(x, z, out var c), y = h + MathF.Sqrt(r * r - d2); if (y > best) { best = y; touch = new Vector3(x, h, z); what = c; bx = x; bz = z; }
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
            if (d.y > -0.99f) { if (Ground.Open) return 0; throw new Exception("only downwards"); } float rest = Ground.Touch(a, r, out var touch, out var c), t = a.y - rest; if (t > l || t <= 0f) return 0;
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
                if (!Go(ref p, s)) {
                    // Along whatever it met, as the real one slides: the least turn that lets it through.
                    f |= CollisionFlags.Sides; bool past = false; for (int k = 1; k <= 5 && !past; k++) for (int side = -1; side <= 1 && !past; side += 2) { float t = side * k * 15f * MathF.PI / 180f, c = MathF.Cos(t), e = MathF.Sin(t); past = Go(ref p, new Vector3(s.x * c + s.z * e, 0f, s.z * c - s.x * e) * c); }
                }
            }
            p.y += d.y; float up = Support(p); isGrounded = p.y <= up + 0.001f; if (p.y < up) { p.y = up; f |= CollisionFlags.Below; }
            transform.position = p; return f;
        }
        bool Go(ref Vector3 p, Vector3 s) { var q = p + s; float up = Support(q); if (up - q.y > stepOffset) return false;
            // Steeper than it may climb, and for longer than a step is high.
            float far = MathF.Sqrt(s.x * s.x + s.z * s.z); if (far > 1e-5f && up > p.y + 1e-4f) { var on = p + s * (0.3f / far); if (Support(p + s * (0.1f / far)) - Support(p) > 0.1f * MathF.Tan(slopeLimit * MathF.PI / 180f) && Support(on) - Support(p) > MathF.Max(stepOffset, 0.3f * MathF.Tan(slopeLimit * MathF.PI / 180f))) return false; }
            if (Ground.Faces && up > p.y + 1e-4f)
            {
                const float e = 0.08f; float gx = (Support(q + new Vector3(e, 0f, 0f)) - Support(q - new Vector3(e, 0f, 0f))) / (2f * e), gz = (Support(q + new Vector3(0f, 0f, e)) - Support(q - new Vector3(0f, 0f, e))) / (2f * e), g = MathF.Sqrt(gx * gx + gz * gz), most = MathF.Tan(slopeLimit * MathF.PI / 180f);
                if (g > most && Support(q + new Vector3(gx, 0f, gz) * (0.3f / g)) - p.y > MathF.Max(stepOffset, 0.3f * most)) return false;
            }
            if (up > q.y) q.y = up; p = q; return true; }
    }
}
