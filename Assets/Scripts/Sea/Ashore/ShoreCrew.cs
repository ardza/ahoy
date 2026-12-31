using System.Diagnostics;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The crew ashore together, for whoever leads: who is off the raft, and that she doesn't leave without them. Asking to push off, or
    /// starting to paddle, calls them back first; she stays on the sand until they sit. Pip, Oda, Doc, as everywhere.
    /// </summary>
    public sealed class ShoreCrew
    {
        public const int Count = LegState.CrewCount;
        /// The longest she waits. Whoever is further away than that swims after her.
        public const float LongestWait = 9f;
        const float Patience = 1.6f, Grace = 2f;

        public readonly ShoreScene Scene = new ShoreScene();
        public readonly ShoreMind[] Minds = new ShoreMind[Count];
        readonly LegPlan plan; readonly bool[] asked = new bool[2]; readonly float[] since = new float[2]; float called, idle;

        /// Somebody is off the raft, and she should lie where she is.
        public bool Hold { get; private set; }

        /// seats: where each of them sits on the raft, or null for whoever isn't aboard. solid: as for ShoreGround.
        public ShoreCrew(LegPlan p, LegShore walked, Vector3?[] seats, System.Collections.Generic.IEnumerable<Vector3> solid = null)
        {
            plan = p;
            Scene.Ground = new ShoreGround(p.Shape, walked, p.Island.Radius, solid);
            for (int i = 0; i < Count; i++) if (seats[i] is Vector3 at) Minds[i] = i == 1 ? new OdaAshore(at) : new Castaway(at);
        }

        /// Call until it is ready, once LegShore is.
        public void Work(Stopwatch clock, double ms) => Scene.Ground.Work(clock, ms);
        public bool Ready => Scene.Ground.Ready;

        public bool AllAboard { get { foreach (var m in Minds) if (m != null && !m.Seated) return false; return true; } }

        /// Asked to push off: true if that has to wait, and it is remembered. who: 0 host, 1 guest.
        public bool Wait(int who) { if (!Ready || AllAboard) return false; if (!asked[who]) since[who] = 0f; asked[who] = true; return true; }

        /// A push that was waiting and can be given now.
        public bool Push(out int who)
        {
            for (who = 0; who < 2; who++) if (asked[who] && (AllAboard || Scene.Gone)) { asked[who] = false; return true; }
            return false;
        }

        /// paddling: a captain aboard is pulling at the water.
        public void Tick(in LegState s, bool paddling, float dt)
        {
            if (!Ready || dt <= 0f) return;
            var c = Scene.Captains; Scene.Aground = s.Aground;
            Scene.RaftAt = plan.Island.ToLocal(s.At); Scene.RaftHeading = s.Heading - plan.Island.Facing; Scene.Raft = s.Frame.Any; Scene.Ground.SetRaft(Scene.Raft, Scene.RaftAt, Scene.RaftHeading);
            // Who asked and then didn't get on, or has left, has changed their mind.
            for (int i = 0; i < 2; i++) if (asked[i]) { since[i] += dt; if (!c[i].Here || since[i] > Patience && !c[0].Aboard && !c[1].Aboard) asked[i] = false; }
            idle = paddling && s.Aground ? 0f : idle + dt; bool all = AllAboard;
            if (!s.Frame.Floats) { asked[0] = asked[1] = paddling = false; called = 0f; Scene.Gone = false; }
            Scene.Leaving = asked[0] || asked[1] || paddling && s.Aground || called > 0f && idle < Grace;
            called = Scene.Leaving && !all ? called + dt : 0f;
            if (all) Scene.Gone = false; else if (called > LongestWait) Scene.Gone = true;
            foreach (var m in Minds) m?.Tick(Scene, dt);
            Hold = !AllAboard && !Scene.Gone;
        }

        /// How they are, on the chart.
        public void Tell(LegMate[] into)
        {
            for (int i = 0; i < Count; i++)
            {
                var m = Minds[i]; if (m == null || m.Seated) { into[i] = default; continue; }
                into[i] = new LegMate { Phase = m.Phase, With = m.Called ? (byte)3 : (byte)m.With, At = plan.Island.ToChart(m.At), Heading = m.Heading + plan.Island.Facing, Speed = m.Speed }; foreach (int n in m.Arms) into[i].Load(n);
            }
        }
    }
}
