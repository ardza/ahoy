using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>One of the crew on their feet ashore: goes where they want to be, by a way that is open all along, and nowhere else.</summary>
    public sealed class ShoreWalker
    {
        const float Quicken = 9f, Slow = 7f, Swing = 720f, Again = 0.4f;
        readonly ShoreGround ground; readonly Vector2[] path = new Vector2[1024];
        int count, next; Vector2 planned; float wait; bool any;

        public Vector2 At;
        /// Degrees in the island's own space, and metres a second over the ground.
        public float Heading, Speed;
        /// There is no way to where they last wanted to go.
        public bool Lost { get; private set; }

        public ShoreWalker(ShoreGround g) { ground = g; }

        /// Somewhere else altogether, standing still.
        public void Put(Vector2 at, float heading) { At = at; Heading = heading; Forget(); }
        public void Forget() { any = false; count = next = 0; Speed = wait = 0f; Lost = false; }

        /// A moment's walking. True once they are within near of it, or as close as one can get, and at rest.
        public bool Walk(Vector2 goal, float near, float top, float dt)
        {
            wait -= dt; bool there = Chart2.Dist(At, goal) <= near;
            if (there) return Halt(dt);
            if (wait <= 0f && (!any || Lost || Chart2.Dist(goal, planned) > 0.5f))
            {
                wait = Again; planned = goal; any = true; count = ground.Way(At, goal, path); next = 0; Lost = count == 0;
            }
            if (next >= count) { Speed = 0f; return !Lost && Chart2.Dist(goal, planned) <= 0.5f; }
            // Straight for the furthest point that lies open.
            for (int k = Mathf.Min(count - 1, next + 9); k > next; k--) if (ground.Straight(At, path[k])) { next = k; break; }
            float left = Chart2.Dist(At, path[next]); for (int i = next + 1; i < count && left < 6f; i++) left += Chart2.Dist(path[i - 1], path[i]);
            Go(Mathf.Min(top, Mathf.Sqrt(2f * Slow * Mathf.Max(0.0004f, left))), dt);
            return next >= count;
        }

        /// Straight after something close by that is itself moving, without slowing down for it. False if the ground between isn't open.
        public bool Chase(Vector2 it, float top, float dt)
        {
            if (!ground.Straight(At, it)) return false;
            path[0] = planned = it; count = 1; next = 0; any = true; Lost = false; wait = 0f;
            Go(Mathf.Min(top, 2.5f + 6f * Chart2.Dist(At, it)), dt, 100f); return true;
        }

        /// Comes to a stop along the way they were going. True at rest.
        public bool Halt(float dt) { if (Speed < 0.6f || next >= count) { Speed = 0f; any = false; count = next = 0; return true; } Go(0f, dt); return false; }

        /// sharp: how far round they have to turn before it slows them down.
        void Go(float want, float dt, float sharp = 45f)
        {
            var way = path[next] - At; float off = way.sqrMagnitude > 1e-6f ? Mathf.Abs(Chart2.Turn(Heading, Chart2.Heading(way))) : 0f;
            if (off > 1f) Face(Chart2.Heading(way), dt);
            if (off > sharp) want = Mathf.Min(want, 0.7f); // round first, then off
            Speed = Mathf.MoveTowards(Speed, want, (want > Speed ? Quicken : off > sharp ? 60f : 14f) * dt);
            float go = Speed * dt; var was = At;
            while (go > 1e-6f && next < count)
            {
                var d = path[next] - At; float l = d.magnitude; if (l <= go) { At = path[next]; go -= l; next++; } else { At += d * (go / l); go = 0f; }
            }
            if (next >= count && go > 0f && dt > 0f) Speed = Chart2.Dist(was, At) / dt;
        }

        /// Turns towards this. True once they face it.
        public bool Face(float heading, float dt) { float t = Chart2.Turn(Heading, heading), most = Swing * dt; Heading += Mathf.Clamp(t, -most, most); return Mathf.Abs(t) <= most; }
    }
}
