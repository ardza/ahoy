using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The crew ashore in the world. Whoever leads thinks for them here; every PC shows them from LegState. While one of them has the other end
    /// of something, each PC puts them at the far side of the captain as that PC shows the captain, so that no lag ever comes between the two.
    /// </summary>
    public sealed class ShoreRig
    {
        /// From a captain's middle to hers, for something this deep.
        static float Reach(ItemDef d) => 0.85f + 0.8f * Mathf.Min(d.Bounds.z, 1.2f);
        const float Afloat = 0.95f, Wades = 0.75f;

        sealed class Shown { public AshorePhase Phase; public float Time, Tie, Pace; public Vector3 At, From; public bool Any, Called; }

        readonly LegSea sea; readonly Shown[] shown = { new Shown(), new Shown(), new Shown() }; readonly Stopwatch clock = new Stopwatch();
        ShoreCrew crew; float age; bool greeted;
        /// Where one can walk, once somebody has asked. For the crabs too.
        internal ShoreGround Ground => crew?.Scene.Ground;

        public ShoreRig(LegSea s) { sea = s; }

        public void End() { for (int i = 0; i < shown.Length; i++) CrewRig.Current?.BackAboard(i); CaptainHands.Help = 0f; }

        // ------------------------------------------------------------ whoever leads

        /// Something asked for that has to wait until they are all aboard. True: it is kept here for now.
        public bool Keeps(in LegAsk ask, int who) => crew != null && ask.Deed == LegDeed.PushOff && sea.State.Aground && crew.Wait(who);

        /// Before the voyage takes its step.
        public void Think(in LegAsk one, in LegAsk two, float dt)
        {
            age += dt; var v = sea.Leg.Voyage;
            if (crew == null) { Begin(); return; }
            if (!crew.Ready) { clock.Restart(); crew.Work(clock, 0.7); return; }
            var s = crew.Scene; Look(0, Links.Player, one.Aboard); Look(1, Net.Duo.FriendAtSea ? Net.Duo.Friend : null, two.Aboard);
            s.Heavy.Clear(); var live = ItemSpawner.Live;
            for (int i = 0; i < live.Count; i++)
            {
                var it = live[i]; if (it == null || it.Def == null || it.Def.Size != ItemSize.Heavy || it.Held || it.Aboard || !it.gameObject.activeInHierarchy) continue;
                if (Under != null && Under.Holds(OnIsland(it.transform.position))) continue;
                var p = Local(it.transform.position); if (s.Ground.Height(p) > ShoreGround.Deepest) s.Heavy.Add(p);
            }
            crew.Tick(sea.State, Pulls(one) || Pulls(two), dt); crew.Tell(v.CrewAshore); v.HoldFast = crew.Hold;
            while (crew.Push(out int who)) sea.Leg.Do(new LegAsk { Deed = LegDeed.PushOff }, who);
        }

        static bool Pulls(in LegAsk a) => a.Aboard && a.Paddling && (Mathf.Abs(a.Push) > 0.1f || Mathf.Abs(a.Turn) > 0.1f);

        /// As soon as it is known where one can walk.
        void Begin()
        {
            var rig = CrewRig.Current; if (rig == null || sea.Leg.Shore == null || !sea.Leg.Shore.Ready) return;
            List<Vector3> solid = null;
            if ((sea.State.More & LegMore.Cairns) != 0) { if (!sea.Plan.Cairns.Ready) return; solid = new List<Vector3>(); foreach (var c in sea.Plan.Cairns.Cairns) solid.Add(new Vector3(c.At.x, c.At.z, 0.3f)); }
            if ((sea.State.More & LegMore.Crabs) != 0 && CrabPlaces.Of(sea.Plan.Shape) is CrabPlaces heap) (solid ??= new List<Vector3>()).Add(new Vector3(heap.Heap.x, heap.Heap.y, CrabPlaces.Thick));
            var seats = new Vector3?[ShoreCrew.Count]; for (int i = 0; i < seats.Length && i < rig.Count; i++) if (rig.Seat(i, out var at)) seats[i] = at;
            crew = new ShoreCrew(sea.Plan, sea.Leg.Shore, seats, solid);
        }

        Vector2 Local(Vector3 world) => sea.Plan.Island.ToLocal(sea.Plan.OnChart(world));

        // She doesn't go into the cave: while a captain is in there she keeps to the mouth nearest them, and lets go of what they carry between them.
        CavePlan Under => sea.Plan.Shape.Under; readonly bool[] within = new bool[2];
        Vector3 OnIsland(Vector3 world) => sea.Island.transform.InverseTransformPoint(world);

        void Look(int who, IPlayer p, bool aboard)
        {
            ref var c = ref crew.Scene.Captains[who];
            c = default; if (p == null || p.Transform == null) return;
            c.Here = true; c.Aboard = aboard; c.Wet = p.InWater; c.At = Local(p.Transform.position); c.Heading = p.Transform.eulerAngles.y - sea.Plan.Island.Facing;
            var h = Heavy(p); if (h != null) { c.Laden = true; c.Reach = Reach(h); }
            if (Under == null) return; var at = OnIsland(p.Transform.position); var ahead = Chart2.Dir(c.Heading) * c.Reach;
            within[who] = Under.Holds(at, within[who] ? 0.8f : 0f); // a little slack, or she'd take hold and let go on the threshold
            if (within[who]) { c.At = Under.Wait(at); c.Wet = c.Laden = false; } else if (c.Laden && Under.Holds(at + new Vector3(ahead.x, 0f, ahead.y), 0.5f)) c.Laden = false;
        }

        static ItemDef Heavy(IPlayer p) { var held = p.Held; for (int i = 0; i < held.Count; i++) if (held[i].Size == ItemSize.Heavy) return held[i]; return null; }

        // ------------------------------------------------------------ every PC

        /// After the raft has been put in its place.
        public void Show(float dt)
        {
            var rig = CrewRig.Current; var raft = Raft.Current; float help = 0f; if (rig == null || raft == null || dt <= 0f) return;
            for (int i = 0; i < shown.Length && i < rig.Count; i++)
            {
                var m = sea.State.Crew[i]; var s = shown[i];
                if (m.Phase == AshorePhase.Seated || !rig.Seat(i, out var seat)) { if (s.Any) { rig.BackAboard(i); if (s.Phase != AshorePhase.Seated) Sfx.PlayAt("land_raft", s.At, 0.7f); s.Any = s.Called = false; s.Phase = AshorePhase.Seated; } continue; }
                var ground = sea.Plan.World(m.At, Height(m.At)); var chair = raft.transform.TransformPoint(seat);
                if (!s.Any) { s.Any = true; s.At = s.From = chair; s.Tie = s.Pace = 0f; s.Phase = AshorePhase.Seated; }
                if (m.Phase != s.Phase) { Changed(rig, i, s, m); s.Phase = m.Phase; s.Time = 0f; s.From = s.At; }
                s.Time += dt; if (m.With == 3 && !s.Called) Call(); s.Called = m.With == 3;

                var at = ground; float yaw = m.Heading; bool wet = false; ItemObject load = null;
                if (m.Phase == AshorePhase.Hopping) at = Arc(chair, ground, s.Time / ShoreMind.HopSeconds, 0.35f);
                else if (m.Phase == AshorePhase.Boarding) at = Arc(s.From, chair, s.Time / ShoreMind.BoardSeconds, 0.45f);
                else if (m.Phase == AshorePhase.Swimming) { float top = sea.SeaAt(ground); wet = top - ground.y > Wades; if (wet) at.y = top - Afloat; }

                // At her end of it: from the captain as they are seen here.
                var p = m.Phase != AshorePhase.Carrying ? null : m.With == Net.Duo.Me + 1 ? Links.Player : Net.Duo.Friend; var def = p != null && p.Transform != null ? Heavy(p) : null;
                s.Tie = Mathf.MoveTowards(s.Tie, def != null ? 1f : 0f, dt * 5f);
                if (def != null)
                {
                    var end = p.Transform.position + Flat(p.Transform.forward) * Reach(def); float k = Mathf.SmoothStep(0f, 1f, s.Tie), off = Mathf.Sqrt((end.x - at.x) * (end.x - at.x) + (end.z - at.z) * (end.z - at.z));
                    // Where a tree or the raft is in the way she is where the host says, and not inside it.
                    k *= 1f - Mathf.Clamp01((off - 1.2f) / 0.8f); at = Vector3.Lerp(at, end, k); at.y = Height(sea.Plan.OnChart(at)); yaw = Mathf.LerpAngle(yaw, p.Transform.eulerAngles.y + 180f, k); load = Held(p, def);
                    if (m.With == Net.Duo.Me + 1) help = 1f;
                }
                // Her feet keep step with what is seen, whatever the host's numbers say.
                var gone = at - s.At; gone.y = 0f; float along = Vector3.Dot(gone, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward) / dt, pace = gone.magnitude / dt; if (along < 0f) pace = -pace;
                s.Pace = Mathf.Lerp(s.Pace, Mathf.Clamp(pace, -7f, 7f), 1f - Mathf.Exp(-14f * dt)); s.At = at;
                rig.ShowAshore(i, new CrewAshore { Phase = m.Phase, At = at, Yaw = yaw, Speed = s.Pace, Wet = wet, Load = load }, dt);
            }
            CaptainHands.Help = Mathf.MoveTowards(CaptainHands.Help, help, dt * 2.5f);
        }

        float Height(Vector2 chart) { var l = sea.Plan.Island.ToLocal(chart); return sea.Plan.Shape.Height(l.x, l.y); }
        static Vector3 Arc(Vector3 a, Vector3 b, float t, float up) { t = Mathf.Clamp01(t); var p = Vector3.Lerp(a, b, t); p.y += up * 4f * t * (1f - t); return p; }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }

        /// The thing itself, for her hands to meet: the heavy one closest to this captain that is in somebody's hands.
        static ItemObject Held(IPlayer p, ItemDef def)
        {
            ItemObject best = null; float near = 4f; var live = ItemSpawner.Live;
            for (int i = 0; i < live.Count; i++) { var it = live[i]; if (it == null || it.Def != def || !it.Held) continue; float d = (it.transform.position - p.Transform.position).sqrMagnitude; if (d < near) { near = d; best = it; } }
            return best;
        }

        /// What is heard of it, the same on both PCs.
        void Changed(CrewRig rig, int i, Shown s, in LegMate now)
        {
            string id = rig.Id(i);
            switch (now.Phase)
            {
                case AshorePhase.Hopping: Sfx.PlayAt("jump", s.At, 0.6f); if (!greeted) { greeted = true; Sfx.Bark(id, id + "_ashore"); } break;
                case AshorePhase.Boarding: Sfx.PlayAt("jump", s.At, 0.6f); break;
                case AshorePhase.Carrying: Sfx.PlayAt("grab", s.At, 0.7f); Sfx.Bark(id, id + "_lift"); break;
                case AshorePhase.Swimming: Sfx.PlayAt("splash_small", s.At, 0.7f); break;
            }
            if (s.Phase == AshorePhase.Hopping) Sfx.PlayAt("land", s.At, 0.5f);
        }

        /// Somebody wants to be off while they are still ashore: a call at once, and she runs.
        static void Call() => Sfx.Bark("oda", "oda_back");
        /// Said at once on the PC of whoever asks, before word has gone round.
        public void Asked() { foreach (var m in sea.State.Crew) if (m.Phase != AshorePhase.Seated && m.With != 3) Call(); }
    }
}
