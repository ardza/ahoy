using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>The main deck seen from above: what's in the way, for the crew's routes and for sliding cargo.</summary>
    public static class DeckPlan
    {
        public const float Inner = ShipLayout.DeckHalfWidth - 0.15f;

        public static Rect StairsRect
        {
            get
            {
                float h = ShipLayout.StairsWidth * 0.5f, x = ShipLayout.SternStairsTop.x;
                return Rect.MinMaxRect(x - h, ShipLayout.SternStairsTop.z, x + h, ShipLayout.SternStairsBottom.z);
            }
        }

        /// The deck pump, just aft of the mast.
        static readonly Rect Pump = Rect.MinMaxRect(-0.3f, -3.95f, 0.22f, -3.5f);

        public static bool Free(float x, float z, float radius)
        {
            if (Mathf.Abs(x) > Inner - radius || z < ShipLayout.DeckAft + radius || z > ShipLayout.DeckFore - radius) return false;
            if (Near(ShipLayout.Hatch, x, z, radius) || Near(ShipLayout.AftHatch, x, z, radius) || Near(StairsRect, x, z, radius) || Near(Pump, x, z, radius)) return false;
            float dx = x - ShipLayout.MastBase.x, dz = z - ShipLayout.MastBase.z, r = radius + ShipLayout.MastRadius;
            return dx * dx + dz * dz >= r * r;
        }

        static bool Near(Rect r, float x, float z, float d)
        {
            float dx = Mathf.Max(0f, Mathf.Max(r.xMin - x, x - r.xMax)), dz = Mathf.Max(0f, Mathf.Max(r.yMin - z, z - r.yMax));
            return dx * dx + dz * dz < d * d - 1e-6f;
        }

        public static bool ClearLine(Vector3 a, Vector3 b, float radius)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 0.1f));
            for (int i = 0; i <= n; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)n);
                if (!Free(p.x, p.z, radius)) return false;
            }
            return true;
        }

        const float Pad = 0.36f;

        /// Shortest walk across the deck round the hatches, mast and stairs. Always ends at `to`; if either end is
        /// somewhere awkward it still returns a sensible straight line rather than nothing.
        public static List<Vector3> Route(Vector3 from, Vector3 to)
        {
            from.y = to.y = 0f;
            var path = new List<Vector3>();
            const float r = 0.34f;
            from = Nudge(from, r);
            var end = Nudge(to, r);
            if (!ClearLine(from, end, r))
            {
                var h = ShipLayout.Hatch;
                var h2 = ShipLayout.AftHatch;
                var s = StairsRect;
                var m = ShipLayout.MastBase;
                float k = ShipLayout.MastRadius + Pad + 0.05f;
                var nodes = new List<Vector3>
                {
                    from, end,
                    P(h.xMin - Pad, h.yMin - Pad), P(h.xMax + Pad, h.yMin - Pad), P(h.xMax + Pad, h.yMax + Pad), P(h.xMin - Pad, h.yMax + Pad),
                    P(h2.xMin - Pad, h2.yMin - Pad), P(h2.xMax + Pad, h2.yMin - Pad), P(h2.xMax + Pad, h2.yMax + Pad), P(h2.xMin - Pad, h2.yMax + Pad),
                    P(m.x - k, m.z), P(m.x + k, m.z), P(m.x, m.z + k), P(Pump.xMin - Pad, Pump.yMin - Pad), P(Pump.xMax + Pad, Pump.yMin - Pad),
                    P(Pump.xMin - Pad, Pump.yMax), P(Pump.xMax + Pad, Pump.yMax), P(m.x - k, m.z + k), P(m.x + k, m.z + k),
                    P(s.xMin - Pad, s.yMax + Pad), P(s.xMin - Pad, s.yMin + 0.5f),
                };
                int n = nodes.Count;
                var cost = new float[n];
                var prev = new int[n];
                var done = new bool[n];
                for (int i = 0; i < n; i++) { cost[i] = float.PositiveInfinity; prev[i] = -1; }
                cost[0] = 0f;
                for (int step = 0; step < n; step++)
                {
                    int u = -1;
                    for (int i = 0; i < n; i++) if (!done[i] && !float.IsPositiveInfinity(cost[i]) && (u < 0 || cost[i] < cost[u])) u = i;
                    if (u < 0 || u == 1) break;
                    done[u] = true;
                    for (int v = 0; v < n; v++)
                    {
                        if (done[v]) continue;
                        float c = cost[u] + Vector3.Distance(nodes[u], nodes[v]);
                        if (c < cost[v] && ClearLine(nodes[u], nodes[v], r)) { cost[v] = c; prev[v] = u; }
                    }
                }
                if (prev[1] >= 0)
                {
                    for (int v = prev[1]; v > 0; v = prev[v]) path.Add(nodes[v]);
                    path.Reverse();
                }
            }
            path.Add(to);
            return path;
        }

        /// The nearest clear spot, searching outwards.
        public static Vector3 Nudge(Vector3 p, float radius)
        {
            if (Free(p.x, p.z, radius)) return p;
            for (float d = 0.1f; d < 6f; d += 0.1f)
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Mathf.PI / 12f, x = p.x + Mathf.Sin(a) * d, z = p.z + Mathf.Cos(a) * d;
                    if (Free(x, z, radius)) return new Vector3(x, p.y, z);
                }
            return new Vector3(0f, p.y, 5.4f);
        }

        static Vector3 P(float x, float z) => new Vector3(x, 0f, z);
    }

    /// <summary>
    /// A barrel or crate that slides with the tilt. Moved by these sums rather than the physics engine, so it never
    /// jitters, never climbs a wall and never corks a doorway.
    /// </summary>
    public sealed class SlideBody
    {
        public Vector2 Pos, Vel;
        public float Radius, Friction;
        /// Lashed down until the first big roll.
        public bool Loose;
        /// Went out through the gangway.
        public bool Overboard;
        /// Speed of the last knock this step, for sounds.
        public float Knock;

        public const float MaxSpeed = 7f;
        /// Half width of the space kept clear in front of each door.
        public const float DoorClear = 1.05f;

        /// `g` is the part of gravity along the deck (x, z).
        public void Step(float dt, Vector2 g)
        {
            Knock = 0f;
            if (!Loose || Overboard) return;
            float speed = Len(Vel), pull = Len(g), grip = Friction * ShipMotion.GravityStrength;
            if (speed < 0.05f && pull < grip * 1.2f) { Vel = new Vector2(0f, 0f); return; }
            Vel = new Vector2(Vel.x + g.x * dt, Vel.y + g.y * dt);
            speed = Len(Vel);
            float slowed = Mathf.Min(MaxSpeed, Mathf.Max(0f, speed - grip * dt));
            if (speed > 1e-4f) Vel = new Vector2(Vel.x * slowed / speed, Vel.y * slowed / speed);

            int parts = Mathf.Max(1, Mathf.CeilToInt(slowed * dt / 0.1f));
            for (int i = 0; i < parts && !Overboard; i++)
            {
                Pos = new Vector2(Pos.x + Vel.x * dt / parts, Pos.y + Vel.y * dt / parts);
                Keep();
            }
        }

        public void Keep()
        {
            float lim = DeckPlan.Inner - Radius;
            bool gap = Pos.y > ShipLayout.GangwayAft + Radius * 0.6f && Pos.y < ShipLayout.GangwayFore - Radius * 0.6f;
            if (Pos.x < -lim)
            {
                if (gap) { if (Pos.x < -ShipLayout.DeckHalfWidth) Overboard = true; }
                else if (Pos.x < -DeckPlan.Inner + 0.05f) Overboard = true;
                else Hit(1f, 0f, -lim - Pos.x);
            }
            if (Pos.x > lim) Hit(-1f, 0f, Pos.x - lim);
            if (Overboard) return;
            if (Pos.y > ShipLayout.DeckFore - Radius) Hit(0f, -1f, Pos.y - ShipLayout.DeckFore + Radius);
            if (Pos.y < ShipLayout.DeckAft + Radius) Hit(0f, 1f, ShipLayout.DeckAft + Radius - Pos.y);
            Push(ShipLayout.Hatch);
            Push(ShipLayout.AftHatch);
            Push(DeckPlan.StairsRect);
            Away(new Vector2(ShipLayout.MastBase.x, ShipLayout.MastBase.z), ShipLayout.MastRadius);
            // Never settle across a doorway: roll on past it.
            if (Mathf.Abs(Pos.x) < DoorClear && Len(Vel) < 0.6f && (Pos.y > ShipLayout.DeckFore - 1f || Pos.y < ShipLayout.DeckAft + 1f))
                Vel = new Vector2(-1.2f, Vel.y);
        }

        /// Push clear of a round thing.
        public void Away(Vector2 c, float r)
        {
            float dx = Pos.x - c.x, dz = Pos.y - c.y, d = Mathf.Sqrt(dx * dx + dz * dz), need = r + Radius;
            if (d >= need) return;
            if (d < 1e-4f) { dx = 1f; dz = 0f; d = 1f; }
            Hit(dx / d, dz / d, need - Mathf.Min(d, need));
        }

        void Push(Rect r)
        {
            float cx = Mathf.Clamp(Pos.x, r.xMin, r.xMax), cz = Mathf.Clamp(Pos.y, r.yMin, r.yMax);
            float dx = Pos.x - cx, dz = Pos.y - cz, d2 = dx * dx + dz * dz;
            if (d2 >= Radius * Radius) return;
            if (d2 > 1e-8f) { float d = Mathf.Sqrt(d2); Hit(dx / d, dz / d, Radius - d); return; }
            float l = Pos.x - r.xMin, ri = r.xMax - Pos.x, a = Pos.y - r.yMin, f = r.yMax - Pos.y, m = Mathf.Min(Mathf.Min(l, ri), Mathf.Min(a, f));
            if (m == l) Hit(-1f, 0f, l + Radius); else if (m == ri) Hit(1f, 0f, ri + Radius);
            else if (m == a) Hit(0f, -1f, a + Radius); else Hit(0f, 1f, f + Radius);
        }

        void Hit(float nx, float nz, float depth)
        {
            Pos = new Vector2(Pos.x + nx * depth, Pos.y + nz * depth);
            float into = Vel.x * nx + Vel.y * nz;
            if (into >= 0f) return;
            Knock = Mathf.Max(Knock, -into);
            float back = into < -0.8f ? 1.25f : 1f;
            Vel = new Vector2(Vel.x - nx * into * back, Vel.y - nz * into * back);
        }

        static float Len(Vector2 v) => Mathf.Sqrt(v.x * v.x + v.y * v.y);
    }

    /// <summary>The cannon's one dash: starboard side, round the fore end of the hatch, into the port rail.</summary>
    public static class CannonRun
    {
        public static readonly Vector3 From = new Vector3(2.92f, 0f, 3.74f), To = new Vector3(-2.85f, 0f, 4.75f);
        public const float HalfWidth = 0.42f, HalfLength = 0.85f, Rattle = 0.55f, Dash = 1.35f;

        /// 0..1 along the run at t seconds after it breaks loose: a shudder, then faster and faster into the rail.
        public static float At(float t)
        {
            if (t <= 0f) return 0f;
            if (t < Rattle) return 0.02f * Mathf.Sin(t / Rattle * Mathf.PI * 3f) * (t / Rattle);
            float k = Mathf.Clamp01((t - Rattle) / Dash);
            return k * k * (0.55f + 0.45f * k);
        }

        public static Vector3 Place(float t)
        {
            float k = At(t);
            return From + (To - From) * k;
        }

        /// True if a circle at (x, z) touches the cannon when it is `k` along.
        public static bool Touches(float x, float z, float radius, float k)
        {
            var c = From + (To - From) * k;
            var a = (To - From).normalized;
            float dx = x - c.x, dz = z - c.z;
            float along = Mathf.Abs(dx * a.x + dz * a.z), side = Mathf.Abs(dx * a.z - dz * a.x);
            float ox = Mathf.Max(0f, along - HalfLength), oz = Mathf.Max(0f, side - HalfWidth);
            return ox * ox + oz * oz < radius * radius;
        }
    }

    /// Shoves loose cargo out of the cannon's way, to whichever side is nearer.
    public static class CannonPush
    {
        public static void Clear(SlideBody b, float k)
        {
            var c = CannonRun.From + (CannonRun.To - CannonRun.From) * k;
            var a = (CannonRun.To - CannonRun.From).normalized;
            float dx = b.Pos.x - c.x, dz = b.Pos.y - c.z;
            float along = dx * a.x + dz * a.z, side = dx * a.z - dz * a.x;
            float outAlong = CannonRun.HalfLength + b.Radius - Mathf.Abs(along), outSide = CannonRun.HalfWidth + b.Radius - Mathf.Abs(side);
            if (outSide <= outAlong)
            {
                float s = Mathf.Sign(side) * outSide;
                b.Pos = new Vector2(b.Pos.x + a.z * s, b.Pos.y - a.x * s);
            }
            else
            {
                float s = Mathf.Sign(along) * outAlong;
                b.Pos = new Vector2(b.Pos.x + a.x * s, b.Pos.y + a.z * s);
            }
        }
    }

    /// Where the loose deck cargo starts. Clear of doors, stairs and every spawn point.
    public static class DeckCargo
    {
        public struct Piece { public bool Barrel; public Vector2 At; public float Radius, Friction; }
        public static readonly Piece[] All =
        {
            new Piece { Barrel = true, At = new Vector2(1.55f, 6.55f), Radius = 0.36f, Friction = 0.07f },
            new Piece { Barrel = true, At = new Vector2(2.35f, 6.55f), Radius = 0.36f, Friction = 0.09f },
            new Piece { Barrel = true, At = new Vector2(1.95f, -0.95f), Radius = 0.36f, Friction = 0.08f },
            new Piece { Barrel = false, At = new Vector2(1.75f, -2.0f), Radius = 0.44f, Friction = 0.16f },
        };
    }
}
