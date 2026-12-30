using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// A captain, as the crew see them ashore. In the island's own space, like everything here.
    public struct ShoreCaptain
    {
        /// About at all; standing on the raft; in the water.
        public bool Here, Aboard, Wet;
        public Vector2 At; public float Heading;
        /// With something in their arms that is too heavy for one. Reach: from them to whoever has the far end of it.
        public bool Laden; public float Reach;
        public bool Ashore => Here && !Aboard && !Wet;
    }

    /// <summary>Everything the crew need to know this moment, looked up once for all of them.</summary>
    public sealed class ShoreScene
    {
        public ShoreGround Ground;
        /// The raft lies on the sand. Time to go: somebody wants to be off.
        public bool Aground, Leaving;
        /// The raft no longer waits for whoever isn't on her yet.
        public bool Gone;
        public Vector2 RaftAt; public float RaftHeading;
        public readonly ShoreCaptain[] Captains = new ShoreCaptain[2];
        /// Heavy things lying about ashore, in nobody's hands.
        public readonly List<Vector2> Heavy = new List<Vector2>(8);
    }

    /// <summary>
    /// One of the crew ashore: off the raft once she lies still, never far from the captains, and back in their seat before she leaves.
    /// What sets one of them apart goes in Busy. No objects; whoever leads runs it, and everybody shows what it says.
    /// </summary>
    public abstract class ShoreMind
    {
        public const float RunSpeed = 5.2f, SwimSpeed = 2.9f;
        /// How long the leap off the raft and the one back into the seat take.
        public const float HopSeconds = 0.5f, BoardSeconds = 0.6f;
        // Within this of the raft they wait beside her. Further off they come along: not at the captain's heels, but never a long run away.
        const float Home = 15f, Leash = 11f, Close = 6f;
        const float Settled = 1f, LongestHaste = 75f;

        /// Where they sit on her, in her own space.
        readonly Vector2 seat;
        protected ShoreScene Scene { get; private set; }
        protected ShoreGround Ground => Scene.Ground;
        protected ShoreWalker Feet { get; private set; }

        public AshorePhase Phase { get; private set; }
        public int With { get; protected set; }
        /// On the way back, because somebody wants to be off.
        public bool Called => haste > 0f && !Seated;
        public bool Seated => Phase == AshorePhase.Seated;
        public Vector2 At => Feet != null ? Feet.At : default;
        public float Heading => Feet != null ? Feet.Heading : 0f;
        public float Speed { get; private set; }
        /// Seconds in this phase.
        public float Time { get; private set; }
        /// Put into the seat because nothing else worked. For tests: it should never happen.
        public int Forced { get; private set; }

        float still, haste, look; Vector2 a, b, home; float homeHeading; bool along, sat, back;

        protected ShoreMind(Vector3 seat) { this.seat = new Vector2(seat.x, seat.z); }

        public void Tick(ShoreScene s, float dt)
        {
            Scene = s; if (Feet == null) Feet = new ShoreWalker(s.Ground);
            Time += dt; var was = Feet.At; var phase = Phase; Speed = 0f;
            haste = s.Leaving || s.Gone ? haste + dt : 0f; back &= haste > 0f;
            switch (Phase)
            {
                case AshorePhase.Seated: Sit(dt); return;
                case AshorePhase.Hopping:
                    Feet.At = a + (b - a) * Mathf.Clamp01(Time / HopSeconds);
                    if (Time >= HopSeconds) { Feet.Put(b, Feet.Heading); To(AshorePhase.Standing); }
                    return;
                case AshorePhase.Boarding:
                    Feet.At = a + (Ground.OnRaft(seat.x, seat.y) - a) * Mathf.Clamp01(Time / BoardSeconds);
                    if (Time >= BoardSeconds) { sat = true; still = 0f; With = 0; To(AshorePhase.Seated); }
                    return;
            }
            // She can go under way with nobody left behind, whatever happens.
            if (haste > LongestHaste) { Forced++; sat = true; still = 0f; With = 0; To(AshorePhase.Seated); return; }
            if (haste > 0f) Return(dt);
            else if (!Busy(dt)) { With = 0; Wait(dt); }
            if (phase != AshorePhase.Swimming && Phase != AshorePhase.Boarding && dt > 0f) Speed = Chart2.Dist(was, Feet.At) / dt;
        }

        protected void To(AshorePhase p) { if (p == Phase) return; Phase = p; Time = 0f; }

        /// Something of their own to do now. False: nothing, so they wait or come along.
        protected abstract bool Busy(float dt);

        void Sit(float dt)
        {
            Feet.At = Ground.OnRaft(seat.x, seat.y); Feet.Heading = Scene.RaftHeading + 90f;
            bool ashore = Scene.Captains[0].Ashore || Scene.Captains[1].Ashore;
            // After coming back aboard they stay, unless a captain has gone ashore again.
            if (sat && ashore) sat = false;
            still = Scene.Aground && !Scene.Leaving && !Scene.Gone && !sat ? still + dt : 0f;
            if (still < Settled || (look -= dt) > 0f) return;
            look = 0.7f; if (!Spot(Feet.At, true, out b)) return; // nowhere dry to step off to: they stay where they are
            a = Feet.At; home = b; homeHeading = Chart2.Heading(Ground.RaftSide(b) - b) - 90f; // the raft at their right hand
            Feet.Heading = Chart2.Heading(b - a); along = false; To(AshorePhase.Hopping);
        }

        /// A clear place close beside the raft, as near as can be to here.
        bool Spot(Vector2 near, bool dry, out Vector2 at)
        {
            float best = float.MaxValue; at = default; float hx = ShipLayout.RaftSize.x * 0.5f, hz = ShipLayout.RaftSize.y * 0.5f;
            for (int i = 0; i < 40; i++)
            {
                int e = i / 10; float t = (i % 10 + 0.5f) / 10f * 2f - 1f, out_ = ShoreGround.Beside + 0.25f;
                var p = e == 0 ? Ground.OnRaft(t * hx, hz + out_) : e == 1 ? Ground.OnRaft(t * hx, -hz - out_) : e == 2 ? Ground.OnRaft(hx + out_, t * hz) : Ground.OnRaft(-hx - out_, t * hz);
                if (!Ground.Stand(p)) continue; float h = Ground.Height(p), d = Chart2.Dist(p, near) + (dry && h < 0.15f ? 3f : 0f); if (d < best) { best = d; at = p; }
            }
            return best < float.MaxValue;
        }

        // ------------------------------------------------------------ nothing to do

        void Wait(float dt)
        {
            int who = -1; float near = float.MaxValue;
            for (int i = 0; i < 2; i++) { var c = Scene.Captains[i]; if (!c.Ashore || Chart2.Dist(c.At, home) < Home) continue; float d = Chart2.Dist(c.At, Feet.At); if (d < near) { near = d; who = i; } }
            if (who < 0)
            {
                along = false;
                if (!Feet.Walk(home, 0.15f, RunSpeed * 0.8f, dt)) { To(AshorePhase.Going); return; }
                if (Feet.Face(homeHeading, dt)) To(AshorePhase.Mending); else To(AshorePhase.Standing);
                return;
            }
            if (near > Leash) along = true; else if (near < Close) along = false;
            var at = Scene.Captains[who].At;
            if (along && !Feet.Walk(at, Close - 0.5f, RunSpeed, dt)) { To(AshorePhase.Going); return; }
            Watch(at, dt);
        }

        /// Stands and looks at this.
        protected void Watch(Vector2 at, float dt)
        {
            if (!Feet.Halt(dt)) { To(AshorePhase.Going); return; }
            float to = Chart2.Heading(at - Feet.At); if (Phase != AshorePhase.Standing || Mathf.Abs(Chart2.Turn(Feet.Heading, to)) > 50f) Feet.Face(to, dt);
            To(AshorePhase.Standing);
        }

        // ------------------------------------------------------------ back aboard

        void Return(float dt)
        {
            With = 0; along = false;
            if (Ground.RaftGap(Feet.At) < 1f) { a = Feet.At; Feet.Forget(); Feet.Heading = Chart2.Heading(Scene.RaftAt - a); To(AshorePhase.Boarding); return; }
            if (Phase == AshorePhase.Swimming)
            {
                var way = Ground.RaftSide(Feet.At) - Feet.At; float far = way.magnitude; Feet.At += way * Mathf.Min(1f, SwimSpeed * dt / far); Feet.Heading = Chart2.Heading(way); Speed = SwimSpeed; return;
            }
            To(AshorePhase.Going);
            if ((look -= dt) <= 0f) { look = 0.5f; if (back || !Spot(Feet.At, false, out b)) b = home; } // the nearest side, or if there is no way to that, the one they came from
            // As far as the ground goes. After that there is only water between them.
            if (!Feet.Walk(b, 0.1f, RunSpeed, dt) && !Feet.Lost) return;
            if (Scene.Gone) { Feet.Forget(); To(AshorePhase.Swimming); } else if (!back) { back = true; look = 0f; }
        }
    }

    /// <summary>
    /// Oda: whatever is too heavy for one, she has the other end. A captain takes hold of it as of anything else, and she comes. When one of
    /// them only comes near such a thing she is already on her way to it.
    /// </summary>
    public sealed class OdaAshore : ShoreMind
    {
        /// How near a captain comes to a heavy thing before she sets off, and how near to it she waits.
        const float Notice = 12f, By = 1.7f;
        const float Takes = 0.45f, Slips = 1.15f, Swing = 7.5f, Balk = 0.5f;
        /// Seconds of getting no nearer to somebody who stands and waits before she says so, and how far they have to move before she tries afresh.
        public const float Patience = 8f;
        const float Shrug = 1.6f, Afresh = 2f;
        float balk, bad, tried, least; Vector2 held, gave; bool room;

        public OdaAshore(Vector3 seat) : base(seat) { }

        protected override bool Busy(float dt)
        {
            balk -= dt;
            // Whoever has something first gets her, until it's down.
            if (With > 0 && !Needs(With - 1)) With = 0;
            if (With == 0) { With = Needs(0) ? 1 : Needs(1) ? 2 : 0; tried = 0f; least = float.MaxValue; }
            if (With > 0) { Lift(Scene.Captains[With - 1], dt); return true; }

            float near = Notice; int which = -1, who = 0;
            for (int i = 0; i < Scene.Heavy.Count; i++) for (int k = 0; k < 2; k++)
                    if (Scene.Captains[k].Ashore) { float d = Chart2.Dist(Scene.Heavy[i], Scene.Captains[k].At); if (d < near) { near = d; which = i; who = k; } }
            if (which < 0) return false;
            if (Feet.Walk(Scene.Heavy[which], By, RunSpeed, dt)) Watch(Scene.Captains[who].At, dt); else To(AshorePhase.Going);
            return true;
        }

        bool Needs(int i) => Scene.Captains[i].Ashore && Scene.Captains[i].Laden;

        /// The far end of it.
        static Vector2 End(in ShoreCaptain c) => c.At + Chart2.Dir(c.Heading) * c.Reach;

        void Lift(in ShoreCaptain c, float dt)
        {
            var end = End(c); bool fits = Ground.Stand(end) && Mathf.Abs(Ground.Height(end) - Ground.Height(c.At)) < 0.95f; float off = Chart2.Dist(Feet.At, end);
            if (Phase == AshorePhase.Carrying)
            {
                bad = fits ? 0f : bad + dt; tried = 0f; least = float.MaxValue;
                if (fits)
                {
                    var step = (end - Feet.At) * Mathf.Min(1f, Swing * dt / Mathf.Max(off, 1e-4f)); if (Ground.Clear(Feet.At + step, ShoreGround.Body - 0.05f)) Feet.At += step;
                    Feet.Face(Chart2.Heading(c.At - Feet.At), dt); off = Chart2.Dist(Feet.At, end);
                }
                // Round a tree, up a bank or onto the raft the captain goes alone for a moment.
                if (off > Slips || bad > 0.3f) { balk = Balk; Feet.Forget(); To(AshorePhase.Standing); }
                return;
            }
            bool still = Chart2.Dist(c.At, held) < 0.5f * dt; held = c.At;
            if (Phase == AshorePhase.GivingUp)
            {
                if (Time < Shrug || Chart2.Dist(c.At, gave) < Afresh && (room || !fits)) return;
                tried = 0f; least = float.MaxValue;
            }
            if (off < least - 0.5f) { least = off; tried = 0f; } else if (still) tried += dt;
            if (tried > Patience && !(fits && off < Takes))
            {
                // Openly, and to their face.
                Watch(c.At, dt); if (Phase != AshorePhase.Standing || Mathf.Abs(Chart2.Turn(Feet.Heading, Chart2.Heading(c.At - Feet.At))) > 50f) return;
                gave = c.At; room = fits; Feet.Forget(); To(AshorePhase.GivingUp); return;
            }
            if (fits && balk <= 0f && off < Takes) { Feet.Forget(); bad = 0f; To(AshorePhase.Carrying); return; }
            if (!fits || balk > 0f && off < 2f) { if (Feet.Walk(end, 0.9f, RunSpeed, dt)) Watch(c.At, dt); else To(AshorePhase.Going); return; }
            var to = Round(c, end); if (off > 4f || !Feet.Chase(to, RunSpeed, dt)) Feet.Walk(to, 0.1f, RunSpeed, dt); To(AshorePhase.Going);
        }

        /// Not through the captain, but round them.
        Vector2 Round(in ShoreCaptain c, Vector2 to)
        {
            const float room = 0.6f; var d = to - Feet.At; float l = Chart2.Dot(d, d); if (l < 1e-4f) return to;
            float t = Mathf.Clamp01(Chart2.Dot(c.At - Feet.At, d) / l); var gap = Feet.At + d * t - c.At; if (t <= 0f || t >= 1f || Chart2.Dot(gap, gap) > room * room) return to;
            var ahead = Chart2.Dir(c.Heading); var side = new Vector2(ahead.y, -ahead.x); float s = Chart2.Dot(Feet.At - c.At, side) >= 0f ? 1f : -1f;
            var by = c.At + side * (s * 1.05f) + ahead * 0.8f; if (Ground.Stand(by) && Chart2.Dist(Feet.At, by) > 0.2f) return by;
            by = c.At - side * (s * 1.05f) + ahead * 0.8f; return Ground.Stand(by) && Chart2.Dist(Feet.At, by) > 0.2f ? by : to;
        }
    }
}
