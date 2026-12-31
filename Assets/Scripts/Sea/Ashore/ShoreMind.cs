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
        /// There is a raft, or the beginnings of one. / Where on her there is something to be done, if there is, and she lies still for it.
        public bool Raft = true; public Vector2? Work;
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
        Vector2 seat; internal void SitAt(Vector3 at) => seat = new Vector2(at.x, at.z);
        /// On the sand they have nothing of their own to do, and stay in their seat as long as there is one.
        protected virtual bool Stays => false;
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
        /// What they carry, by number, in the order they got it.
        public readonly List<int> Arms = new List<int>(LegMate.MostArms);
        /// Which captain they'd rather go back to, if one has stayed behind: 0 neither, 1 or 2.
        protected int Fond;
        /// Seconds in this phase.
        public float Time { get; private set; }
        /// Put into the seat because nothing else worked. For tests: it should never happen.
        public int Forced { get; private set; }

        float still, haste, look; Vector2 a, b; protected Vector2 home; float homeHeading; bool along, sat, back;

        protected ShoreMind(Vector3 seat) { this.seat = new Vector2(seat.x, seat.z); }

        public void Tick(ShoreScene s, float dt)
        {
            Scene = s; if (Feet == null) Feet = new ShoreWalker(s.Ground);
            Time += dt; var was = Feet.At; var phase = Phase; Speed = 0f;
            haste = s.Leaving || s.Gone ? haste + dt : 0f; back &= haste > 0f; if (!s.Raft && Phase != AshorePhase.Standing && (Seated || Phase == AshorePhase.Hopping || Phase == AshorePhase.Boarding || Phase == AshorePhase.Swimming)) Thrown();
            if (!Seated && s.Raft && Chart2.Dist(s.RaftAt, homeBy) > 1.2f && Phase != AshorePhase.Hopping && Phase != AshorePhase.Boarding) Settle();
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

        /// How fast they run when they are called.
        protected virtual float Hurry => RunSpeed;

        /// Something of their own to do now. False: nothing, so they wait or come along.
        protected abstract bool Busy(float dt);

        Vector2 homeBy;
        /// Beside her, wherever she lies now.
        void Settle() { homeBy = Scene.RaftAt; if (!Spot(Feet.At, true, out var by)) return; home = by; homeHeading = Chart2.Heading(Ground.RaftSide(by) - by) - 90f; }
        /// There is no raft under them any more: they come ashore where the captains do, each a little way off.
        void Thrown()
        {
            Vector2 at = Scene.RaftAt; for (int k = 0; k < 60; k++) { float a = (k + 3f * Mathf.Abs(seat.y) * 7f) * 2.4f, r = 1.6f + 0.12f * k; var p = Scene.RaftAt + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r; if (Ground.Stand(p) && Ground.Height(p) > 0.2f) { at = p; break; } }
            Feet.Put(at, Scene.RaftHeading); home = at; homeHeading = Scene.RaftHeading; homeBy = Scene.RaftAt; along = sat = back = false; still = haste = 0f; With = 0; To(AshorePhase.Standing);
        }

        void Sit(float dt)
        {
            if (Stays) { Feet.At = Ground.OnRaft(seat.x, seat.y); Feet.Heading = Scene.RaftHeading + 90f; return; }
            Feet.At = Ground.OnRaft(seat.x, seat.y); Feet.Heading = Scene.RaftHeading + 90f;
            bool ashore = Scene.Captains[0].Ashore || Scene.Captains[1].Ashore;
            // After coming back aboard they stay, unless a captain has gone ashore again.
            if (sat && ashore) sat = false;
            still = Scene.Aground && !Scene.Leaving && !Scene.Gone && !sat ? still + dt : 0f;
            if (still < Settled || (look -= dt) > 0f) return;
            look = 0.7f; if (!Spot(Feet.At, true, out b)) return; // nowhere dry to step off to: they stay where they are
            a = Feet.At; home = b; homeBy = Scene.RaftAt; homeHeading = Chart2.Heading(Ground.RaftSide(b) - b) - 90f; // the raft at their right hand
            Feet.Heading = Chart2.Heading(b - a); along = false; To(AshorePhase.Hopping);
        }

        /// A clear place close beside the raft, as near as can be to here.
        protected bool Spot(Vector2 near, bool dry, out Vector2 at)
        {
            float best = float.MaxValue; at = default; float hx = RaftNow.Deck.x * 0.5f, hz = RaftNow.Deck.y * 0.5f;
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
            if (Fond > 0) { var c = Scene.Captains[Fond - 1]; if (c.Ashore && Chart2.Dist(c.At, home) >= Home) { who = Fond - 1; near = Chart2.Dist(c.At, Feet.At); if (near < Close) Fond = 0; } }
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

        /// Kneels beside her where there is something to be done, on the side nearest to it. False: there is nothing.
        protected bool Tends(float dt)
        {
            if (!(Scene.Work is Vector2 w)) { tends = false; return false; } if (!tends || (look -= dt) <= 0f || Chart2.Dist(w, tended) > 0.3f) { tends = true; tended = w; look = 1.5f; if (!Spot(w, false, out b)) return tends = false; }
            if (!Feet.Walk(b, 0.15f, RunSpeed * 0.8f, dt)) { To(AshorePhase.Going); return true; }
            if (Feet.Face(Chart2.Heading(w - Feet.At) - 90f, dt)) To(AshorePhase.Mending); else To(AshorePhase.Standing); return true;
        }
        bool tends; Vector2 tended;

        // ------------------------------------------------------------ back aboard

        void Board() { a = Feet.At; Feet.Forget(); Feet.Heading = Chart2.Heading(Scene.RaftAt - a); To(AshorePhase.Boarding); }

        void Return(float dt)
        {
            With = 0; along = false;
            if (Ground.RaftGap(Feet.At) < 1f) { Board(); return; }
            if (Phase == AshorePhase.Swimming)
            {
                var way = Ground.RaftSide(Feet.At) - Feet.At; float far = way.magnitude; Feet.At += way * Mathf.Min(1f, SwimSpeed * dt / far); Feet.Heading = Chart2.Heading(way); Speed = SwimSpeed; return;
            }
            To(AshorePhase.Going);
            if ((look -= dt) <= 0f) { look = 0.5f; if (back || !Spot(Feet.At, false, out b)) b = home; } // the nearest side, or if there is no way to that, the one they came from
            // As far as the ground goes. After that there is only water between them.
            if (!Feet.Walk(b, 0.1f, Hurry, dt) && !Feet.Lost) return;
            if (Ground.RaftGap(Feet.At) < 2f) { Board(); return; } // no nearer to her on foot, and a long step does it
            if (Scene.Gone) { Feet.Forget(); To(AshorePhase.Swimming); } else if (!back) { back = true; look = 0f; }
        }
    }

    /// <summary>Pip or Doc: in their seat for as long as there is one. When the sea has had the raft they are ashore with the captains, never far from them, and get on the next.</summary>
    public sealed class Castaway : ShoreMind
    {
        public Castaway(Vector3 seat) : base(seat) { }
        protected override bool Stays => true; protected override bool Busy(float dt) => false;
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
        // Things a captain hands her: she waits a moment for more, takes them to the raft, puts them down there one by one, and comes back.
        const float More = 3.5f, FullArms = 0.6f, Near = 5f, Laying = 0.4f, Beside = 1.1f, Walks = 3.7f, WalksBig = 2.6f, Again = 5f, NoWay = 1.2f;
        bool big, off; float since, lay, spot; Vector2 goal; int put = -1;

        public OdaAshore(Vector3 seat) : base(seat) { }

        /// She can have this in her arms now: up to three small things or a single big one, until she sets off with them.
        public bool Accepts(bool large) => With == 0 && !Called && !off && !big && Arms.Count < (large ? 1 : LegMate.MostArms) && (Phase == AshorePhase.Standing || Phase == AshorePhase.Mending || Phase == AshorePhase.Going || Phase == AshorePhase.GivingUp);
        /// From captain number who, 0 or 1.
        public void Give(int number, bool large, int who) { Arms.Add(number); big = large; Fond = who + 1; since = 0f; }
        /// Out of her arms again, for a captain who wants it back.
        public bool TakeBack(int number) { if (!Arms.Remove(number)) return false; since = 0f; if (Arms.Count == 0) Empty(); return true; }
        void Empty() { big = off = false; tried = 0f; least = float.MaxValue; }
        /// Something she puts aboard at this moment, or -1. In her seat it is all that is left.
        public int Puts() { int n = put; put = -1; if (n < 0 && Seated && Arms.Count > 0) { n = Arms[Arms.Count - 1]; Arms.RemoveAt(Arms.Count - 1); if (Arms.Count == 0) Empty(); } return n; }
        protected override float Hurry => big ? RunSpeed * 0.8f : RunSpeed;

        void Fetch(float dt)
        {
            since += dt; var c = Scene.Captains[Mathf.Max(0, Fond - 1)];
            if (!off)
            {
                bool by = c.Ashore && Chart2.Dist(c.At, Feet.At) < Near;
                if (since < (big || Arms.Count == LegMate.MostArms || !by ? FullArms : More)) { if (by) Watch(c.At, dt); else if (Feet.Halt(dt)) To(AshorePhase.Standing); return; }
                off = true; tried = spot = 0f; lay = Laying;
            }
            if (Phase == AshorePhase.GivingUp) { if (Time < Again) return; tried = spot = 0f; }
            if (Ground.RaftGap(Feet.At) < Beside && Feet.Speed < 1f)
            {
                Watch(Ground.RaftSide(Feet.At), dt); if ((lay -= dt) > 0f) return;
                lay = Laying; put = Arms[Arms.Count - 1]; Arms.RemoveAt(Arms.Count - 1); if (Arms.Count == 0) Empty(); return;
            }
            if ((spot -= dt) <= 0f) { spot = Ground.RaftGap(Feet.At) > 12f ? 6f : 0.5f; if (!Spot(Feet.At, false, out goal)) goal = home; } // which side is nearest matters only close by
            var was = Feet.At; Feet.Walk(goal, 0.1f, big ? WalksBig : Walks, dt); To(AshorePhase.Going);
            // No way there: she says so, with it still in her arms, and tries again after a while.
            tried = Chart2.Dist(was, Feet.At) < 0.2f * dt ? tried + dt : 0f; if (tried > NoWay) { Feet.Forget(); To(AshorePhase.GivingUp); }
        }

        protected override bool Busy(float dt)
        {
            balk -= dt; if (Arms.Count > 0) { With = 0; Fetch(dt); return true; }
            // Whoever has something first gets her, until it's down.
            if (With > 0 && !Needs(With - 1)) With = 0;
            if (With == 0) { With = Needs(0) ? 1 : Needs(1) ? 2 : 0; tried = 0f; least = float.MaxValue; }
            if (With > 0) { Lift(Scene.Captains[With - 1], dt); return true; }

            float near = Notice; int which = -1, who = 0;
            for (int i = 0; i < Scene.Heavy.Count; i++) for (int k = 0; k < 2; k++)
                    if (Scene.Captains[k].Ashore) { float d = Chart2.Dist(Scene.Heavy[i], Scene.Captains[k].At); if (d < near) { near = d; which = i; who = k; } }
            if (which < 0) return Tends(dt);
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
