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

        sealed class Shown { public AshorePhase Phase; public float Time, Tie, Pace; public Vector3 At, From; public bool Any, Called; public readonly Load[] Loads = { new Load(), new Load(), new Load() }; }
        /// One thing in their arms: which, where it came from, and where it is in front of them now.
        sealed class Load { public int Number = -1; public Vector3 From, Now; public Quaternion Turn; public float Time; }

        readonly LegSea sea; readonly Shown[] shown = { new Shown(), new Shown(), new Shown() }; readonly Stopwatch clock = new Stopwatch();
        ShoreCrew crew; float age; bool greeted;
        /// Where one can walk, once somebody has asked. For the crabs too.
        internal ShoreGround Ground => crew?.Scene.Ground;

        public ShoreRig(LegSea s) { sea = s; hand = s.Thing("Hand to Oda", () => shown[1].At + Vector3.up * 1.1f, HandReach, CanHand, Handed); hand.Last = true; }

        public void End() { for (int i = 0; i < shown.Length; i++) CrewRig.Current?.BackAboard(i); foreach (var it in ItemSpawner.Live) if (it != null && InArms(it.Number)) it.Held = false; CaptainHands.Help = 0f; }

        // ------------------------------------------------------------ whoever leads

        /// Something asked for that has to wait until they are all aboard. True: it is kept here for now.
        public bool Keeps(in LegAsk ask, int who)
        {
            if (ask.Deed == LegDeed.Hand) { Hand(ask.Which, who); return true; }
            if (ask.Deed == LegDeed.TakeBack) { TakeBack(ask.Which, who); return true; }
            return crew != null && ask.Deed == LegDeed.PushOff && sea.State.Aground && sea.State.Frame.Floats && crew.Wait(who);
        }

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
            var rig = CrewRig.Current; if (rig != null) for (int i = 0; i < crew.Minds.Length && i < rig.Count; i++) if (crew.Minds[i] != null && rig.Seat(i, out var chair)) crew.Minds[i].SitAt(chair); // on another raft they sit somewhere else
            s.Work = Work();
            crew.Tick(sea.State, Pulls(one) || Pulls(two), dt); PutAboard(); crew.Tell(v.CrewAshore); v.HoldFast = crew.Hold;
            while (crew.Push(out int who)) sea.Leg.Do(new LegAsk { Deed = LegDeed.PushOff }, who);
        }

        /// Where on the raft as she lies there something wants doing: a joint that isn't tied, or the worst of what is damaged.
        Vector2? Work()
        {
            ref var s = ref sea.State; if (!s.Wears || !s.Aground || !s.Frame.Any) return null; Vector2 on;
            if (s.Frame.Sort == RaftSort.Logs && s.Frame.Loose && s.Frame.Logs > 1) { int j = 0, e = 0; for (int k = 0; k < (s.Frame.Logs - 1) * RaftFrame.Ends; k++) { j = k / RaftFrame.Ends; e = k % RaftFrame.Ends; if (!s.Frame.IsTied(j, e) && s.Frame.Next(j)) break; } on = s.Frame.KnotAt(j, e); }
            else if (!s.Raft.Worst(s.Wear, out on)) return null;
            Vector2 bow = Chart2.Dir(s.Heading), side = new Vector2(bow.y, -bow.x); return sea.Plan.Island.ToLocal(s.At + side * on.x + bow * on.y);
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
            var rig = CrewRig.Current; var raft = Raft.Current; float help = 0f; if (rig == null || dt <= 0f) return;
            for (int i = 0; i < shown.Length && i < rig.Count; i++)
            {
                var m = sea.State.Crew[i]; var s = shown[i];
                if (m.Phase == AshorePhase.Seated || !rig.Seat(i, out var seat)) { if (s.Any) { rig.BackAboard(i); if (s.Phase != AshorePhase.Seated) Sfx.PlayAt("land_raft", s.At, 0.7f); s.Any = s.Called = false; s.Phase = AshorePhase.Seated; } continue; }
                var ground = sea.Plan.World(m.At, Height(m.At)); var chair = raft != null ? raft.transform.TransformPoint(seat) : ground;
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
                var now = new CrewAshore { Phase = m.Phase, At = at, Yaw = yaw, Speed = s.Pace, Wet = wet, Load = load }; Arms(m, s, ref now, dt);
                rig.ShowAshore(i, now, dt);
            }
            asked -= dt; walks = sea.State.Crew[1].Arms > 0 && sea.State.Crew[1].Phase == AshorePhase.Going ? walks + dt : 0f; CaptainHands.Help = Mathf.MoveTowards(CaptainHands.Help, help, dt * 2.5f);
        }

        // ------------------------------------------------------------ things handed to her

        const float HandReach = 1.9f, HandSeconds = 0.4f, Chest = 1.05f; readonly LegThing hand; float asked, walks;
        OdaAshore Oda => crew?.Minds[1] as OdaAshore;

        /// In the arms of one of the crew, as far as this PC knows.
        internal bool InArms(int number) { if (number >= 0) foreach (var m in sea.State.Crew) for (int k = 0; k < m.Arms; k++) if (m.Arm(k) == number) return true; return false; }
        static ItemObject Find(int number) { var live = ItemSpawner.Live; for (int i = 0; i < live.Count; i++) if (live[i] != null && live[i].Number == number && live[i].gameObject.activeInHierarchy) return live[i]; return null; }

        /// What this captain would hand her, and what they would have back. -1: nothing.
        int ToHand()
        {
            var it = CaptainHands.Own?.Active; ref var m = ref sea.State.Crew[1]; if (it == null || it.Number < 0 || it.Def.Size == ItemSize.Heavy || m.With != 0) return -1;
            bool big = it.Def.Size == ItemSize.Big || m.Arms > 0 && ItemCatalog.Numbered(m.Arm(0))?.Size == ItemSize.Big; return m.Arms >= (big ? 1 : LegMate.MostArms) || sea.Emptying(it.Number) ? -1 : it.Number;
        }
        int ToHave() { ref var m = ref sea.State.Crew[1]; var d = m.Arms > 0 ? ItemCatalog.Numbered(m.Arm(m.Arms - 1)) : null; return d == null || CaptainHands.Own == null || CaptainHands.Own.WouldSwap(d.Size) ? -1 : m.Arm(m.Arms - 1); }

        static bool OnFeet(AshorePhase p) => p == AshorePhase.Standing || p == AshorePhase.Mending || p == AshorePhase.Going || p == AshorePhase.GivingUp;
        bool CanHand(IPlayer p)
        {
            if (asked > 0f || p == null || p.Transform == null || p.InWater || LegSea.OnRaft || Captain.Eating || !shown[1].Any || !OnFeet(sea.State.Crew[1].Phase)) return false;
            // With something already in her arms she may only be coming to a halt: then a moment later she takes this too. Once she really goes there is only having it back.
            bool give = ToHand() >= 0; if (give && walks > 0f) { if (walks < 0.8f) return false; give = false; } if (!give && ToHave() < 0) return false; hand.Words = give ? "Hand to Oda" : "Take it back"; return true;
        }
        void Handed(IPlayer p)
        {
            int give = walks > 0f ? -1 : ToHand(), have = give >= 0 ? -1 : ToHave(); if (give < 0 && have < 0) return;
            asked = 0.7f; sea.Ask(give >= 0 ? LegDeed.Hand : LegDeed.TakeBack, give >= 0 ? give : have); Sfx.PlayAt("grab", shown[1].At + Vector3.up, 0.7f);
        }

        static IPlayer Who(int who) => who == 0 ? Links.Player : Net.Duo.Friend;
        /// Not measured closely: a friend sees both of them a little late.
        bool ByHer(IPlayer p) => p != null && p.Transform != null && !p.InWater && Chart2.Dist(Local(p.Transform.position), Oda.At) < HandReach + 2f;

        void Hand(int n, int who)
        {
            var oda = Oda; var it = Find(n); var p = Who(who); if (oda == null || it == null || it.Aboard || it.Def.Size == ItemSize.Heavy || sea.Emptying(n) || !ByHer(p)) return; bool big = it.Def.Size == ItemSize.Big;
            if (!(who == 0 ? CaptainHands.Own != null && CaptainHands.Own.Has(it) : Net.Duo.FriendHolds(n)) || !oda.Accepts(big) || !Net.Duo.Hang(n, it.transform.position, it.transform.rotation)) return;
            CaptainHands.Own?.Slip(it); Cradle(it); oda.Give(n, big, who);
        }
        void TakeBack(int n, int who)
        {
            var oda = Oda; var it = Find(n); var p = Who(who); if (oda == null || it == null || !oda.Arms.Contains(n) || !OnFeet(oda.Phase) || !ByHer(p) || who == 0 && CaptainHands.Own.WouldSwap(it.Def.Size)) return;
            if (!Net.Duo.Give(n, who)) return; oda.TakeBack(n); if (who != 0) return; Free(it); CaptainHands.Own.Receive(it, false);
        }
        /// What she lays down on the raft, by the same way everything else gets there.
        void PutAboard()
        {
            var oda = Oda; if (oda == null) return;
            for (int n = oda.Puts(); n >= 0; n = oda.Puts()) 
            {
                var it = Find(n) ?? ItemSpawner.Bring(n, shown[1].At + Vector3.up * Chest, Quaternion.identity, sea.transform); if (it == null) continue;
                if (Raft.Current != null && Net.Duo.Haul(n)) Raft.Current.Take(it); else { Free(it); sea.LayAshore(it); } // no raft to put it on: on the sand by the water, never gone
            }
        }

        /// In her arms it is moved by nothing else, and in nobody's way.
        static void Cradle(ItemObject it)
        {
            it.Held = true; it.WetSince = -1f; it.transform.localScale = Vector3.one; var b = it.Body; if (!b.isKinematic) { b.linearVelocity = b.angularVelocity = Vector3.zero; b.isKinematic = true; } b.interpolation = RigidbodyInterpolation.None;
            foreach (var c in it.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        }
        static void Free(ItemObject it) { it.Held = false; it.Body.interpolation = RigidbodyInterpolation.Interpolate; foreach (var c in it.GetComponentsInChildren<Collider>(true)) c.enabled = true; }

        /// The things themselves before her chest, on every PC: over from the hands they were in, then as she goes.
        void Arms(in LegMate m, Shown s, ref CrewAshore now, float dt)
        {
            var turn = Quaternion.Euler(0f, now.Yaw, 0f); float wide = 0f, low = 9f, deep = 0f, up = 0f;
            for (int k = 0; k < LegMate.MostArms; k++)
            {
                var l = s.Loads[k]; int n = m.Arm(k); var d = n < 0 ? null : ItemCatalog.Numbered(n); if (d == null || !Net.Duo.Tied(n)) { l.Number = -1; continue; }
                bool crosswise = d.Bounds.z > d.Bounds.x; float w = crosswise ? d.Bounds.z : d.Bounds.x, z = crosswise ? d.Bounds.x : d.Bounds.z; var it = Find(n) ?? ItemSpawner.Bring(n, now.At + Vector3.up * Chest, turn, sea.transform); if (it == null) continue; // who has only just come hasn't got it yet
                // One before her; two side by side, or behind one another if they are long; the third on top.
                bool longs = w > 0.7f; float x = m.Arms == 1 || k == 2 || longs ? 0f : k == 0 ? -0.5f * w - 0.02f : 0.5f * w + 0.02f, y = k == 2 ? up : d.Size == ItemSize.Big ? Mathf.Max(0.4f, Chest - 0.5f * d.Bounds.y) : 0.92f, fore = (d.Size == ItemSize.Big ? 0.24f : 0.3f) + 0.5f * z + (longs && k == 1 ? 0.2f : 0f);
                var to = new Vector3(x, y, fore); if (l.Number != n) { l.Number = n; l.Time = 0f; l.From = it.transform.position; l.Turn = it.transform.rotation; l.Now = to; } if (!it.Held || it.Body.interpolation != RigidbodyInterpolation.None) Cradle(it);
                l.Time = Mathf.Min(1f, l.Time + dt / HandSeconds); l.Now = Vector3.Lerp(l.Now, to, 1f - Mathf.Exp(-12f * dt)); float t = Mathf.SmoothStep(0f, 1f, l.Time);
                it.transform.SetPositionAndRotation(Vector3.Lerp(l.From, now.At + turn * l.Now, t) + Vector3.up * (0.12f * Mathf.Sin(t * Mathf.PI)), Quaternion.Slerp(l.Turn, turn * Quaternion.Euler(0f, crosswise ? 90f : 0f, 0f), t));
                if (k < 2) { up = Mathf.Max(up, y + d.Bounds.y + 0.01f); wide = Mathf.Max(wide, Mathf.Abs(x) + w * 0.5f); low = Mathf.Min(low, y + 0.3f * Mathf.Min(d.Bounds.y, 0.5f)); deep = Mathf.Max(deep, fore); }
            }
            if (wide <= 0f) return; wide = Mathf.Min(wide, 0.34f); now.Arms = true;
            now.Left = now.At + turn * new Vector3(-wide, low, deep); now.Right = now.At + turn * new Vector3(wide, low, deep);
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
