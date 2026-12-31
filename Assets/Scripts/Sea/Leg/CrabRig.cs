using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The crabs in the world. Whoever leads minds them here (LegCrabs) and moves the things they take; every PC shows them, and lets its own captain
    /// catch one or chase it off. There only while LegMore.Crabs is on.
    /// </summary>
    sealed class CrabRig
    {
        /// In the number that goes with an ask: they got pinched, or have nothing to do with a crab.
        const int Shoo = 16;
        const float Flight = 0.45f;

        sealed class Shown { public CrabBody Body; public LegThing Prompt; public Vector3 At, From; public float Yaw, Along, Flown, Track; public int Has; public GameObject Load; public bool Any; }

        readonly LegSea sea; readonly CrabPlaces places; readonly Shown[] shown = new Shown[LegState.CrabCount]; readonly Stopwatch clock = new Stopwatch();
        LegCrabs mind; ShoreGround ground; bool own; float asked;
        /// Where the friend's last ask came from doesn't matter much: whoever leads knows where they stand.
        static IPlayer Who(int who) => who == 0 ? Links.Player : Net.Duo.Friend;

        internal CrabRig(LegSea s)
        {
            sea = s; places = CrabPlaces.Of(s.Plan.Shape); if (places == null) return;
            var at = new Vector3(places.Heap.x, s.Plan.Shape.Height(places.Heap.x, places.Heap.y), places.Heap.y);
            var heap = Art.Spawn("isle_crab_pile", s.transform, new Vector3(1.6f, 0.45f, 1.6f), new Color(0.82f, 0.76f, 0.62f), new Vector3(0f, 0.2f, 0f));
            heap.transform.SetPositionAndRotation(s.Island.transform.TransformPoint(at), Quaternion.FromToRotation(Vector3.up, s.Island.transform.TransformDirection(s.Plan.Shape.Normal(at.x, at.z))) * s.Island.transform.rotation);
            // The top of a ball, most of it under the sand: something to step over, not to walk through.
            var round = heap.AddComponent<CapsuleCollider>(); round.radius = 1f; round.height = 2f; round.center = new Vector3(0f, -0.56f, 0f);
            for (int i = 0; i < shown.Length; i++)
            {
                int n = i; var c = shown[i] = new Shown { Body = new CrabBody(s.transform) };
                c.Prompt = s.Thing("Catch it", () => c.At + Vector3.up * 0.5f, LegCrabs.Reach, p => Can(n, p), p => Grab(n, p));
            }
        }

        internal void End() { foreach (var c in shown) c?.Body.End(); }

        // ------------------------------------------------------------ this PC's captain

        ref LegCrab State(int i) => ref sea.State.Crabs[i];
        static bool About(LegCrabPhase p) => p == LegCrabPhase.Coming || p == LegCrabPhase.Carrying || p == LegCrabPhase.Fleeing;
        bool Can(int i, IPlayer p) => asked <= 0f && About(State(i).Phase) && shown[i].Any && !p.InWater && !LegSea.OnRaft;
        bool Food => (sea.State.More & LegMore.Fire) != 0;

        /// From in front, while it stands with its claws up, all one gets is pinched.
        internal bool Pinches(int i, Vector3 from)
        {
            var c = shown[i]; if (State(i).Phase != LegCrabPhase.Fleeing || Mathf.Abs(c.Along) > 0.6f) return false;
            var d = from - c.At; d.y = 0f; return Vector3.Angle(d, Quaternion.Euler(0f, c.Yaw, 0f) * Vector3.forward) < 55f;
        }

        void Grab(int i, IPlayer p)
        {
            asked = 0.7f; bool pinched = Pinches(i, p.Transform.position); sea.Ask(LegDeed.Boot, i | (pinched || !Food ? Shoo : 0));
            if (!pinched) { Sfx.PlayAt("grab", shown[i].At, 0.8f); Controls.Rumble(0.15f, 0.3f, 0.1f); return; }
            shown[i].Body.Hop(); Sfx.PlayAt("crab_pinch", shown[i].At, 0.9f); Links.Shake(0.22f, p.Transform.position); Controls.Rumble(0.5f, 0.6f, 0.12f); sea.Body?.Struck(Blow.Nick, HurtBy.Crab, default);
        }

        // ------------------------------------------------------------ whoever leads

        internal bool Keeps(in LegAsk a, int who)
        {
            if (a.Deed != LegDeed.Boot) return false; if (mind == null) return true; int i = a.Which & 15; var p = Who(who);
            if (p == null || p.Transform == null || !mind.Within(i, Local(p.Transform.position))) return true;
            int n = (a.Which & Shoo) == 0 && sea.Fire != null ? sea.Fire.Spare(ShellKind.Crab) : -1;
            if (n < 0) mind.Boot(i); else { mind.Caught(i); News(); sea.Fire.Give(n, who); }
            return true;
        }

        Vector2 Local(Vector3 world) => sea.Plan.Island.ToLocal(sea.Plan.OnChart(world));

        /// Before the voyage takes its step.
        internal void Think(in LegAsk one, in LegAsk two, float dt)
        {
            if (places == null || sea.Leg.Shore == null || !sea.Leg.Shore.Ready) return;
            if (mind == null && !Begin()) return;
            Look(0, Links.Player, one.Aboard); Look(1, Net.Duo.FriendAtSea ? Net.Duo.Friend : null, two.Aboard);
            mind.Loot.Clear(); var raft = Raft.Current; var live = ItemSpawner.Live; for (int k = 0; k < mind.Full.Length; k++) mind.Full[k] = false;
            for (int i = 0; i < live.Count; i++)
            {
                var it = live[i]; if (it == null || it.Number < 0 || !it.gameObject.activeInHierarchy) continue;
                if (it.Aboard) { if (Wanted(it.Def)) mind.Loot.Add(new CrabLoot { Number = it.Number, At = Local(it.transform.position) }); }
                else if (!it.Held) { var l = Local(it.transform.position); for (int k = 0; k < mind.Full.Length; k++) if (Chart2.Dist(l, places.Slot(k, sea.Plan.Shape.Landing)) < 0.8f) mind.Full[k] = true; }
            }
            bool aground = sea.State.Aground && raft != null;
            if (own) ground.SetRaft(raft != null, sea.Plan.Island.ToLocal(sea.State.At), sea.State.Heading - sea.Plan.Island.Facing);
            mind.Step(aground, dt); News(); mind.Tell(sea.Leg.Voyage.CrabsNow, sea.Plan.Island);
        }

        /// As soon as it is known where one can walk. The crew's own map of it does, if they have one.
        bool Begin()
        {
            if (ground == null) { ground = sea.CrewGround(out bool wait); if (ground == null) { if (wait) return false; own = true; ground = new ShoreGround(sea.Plan.Shape, sea.Leg.Shore, sea.Plan.Island.Radius, new[] { new Vector3(places.Heap.x, places.Heap.y, CrabPlaces.Thick) }); } }
            if (!ground.Ready) { if (own) { clock.Restart(); ground.Work(clock, 0.7); } return false; }
            mind = new LegCrabs(sea.Plan.Seed, ground, places, sea.Plan.Shape.Landing); return true;
        }

        void Look(int who, IPlayer p, bool aboard)
        {
            ref var c = ref mind.Captains[who]; c = default; if (p == null || p.Transform == null) return;
            var v = p.Velocity; v.y = 0f; c.Here = true; c.Aboard = aboard; c.At = Local(p.Transform.position); c.Speed = v.magnitude;
        }

        /// Never the oar, the Bell, anything to eat or drink, or what is too heavy for three of them.
        internal static bool Wanted(ItemDef d)
        {
            if (d == null || d.Size == ItemSize.Heavy || CargoIsFood(d)) return false;
            switch (d.Id) { case "oar": case "bell": case "pole": case "hooks": case "driftwood": return false; default: return true; }
        }
        static bool CargoIsFood(ItemDef d) => d.Id == "water" || d.Id == "hardtack" || d.Id == "limes" || ItemCatalog.IsFish(d.Id) || System.Array.IndexOf(ItemCatalog.Shellfish, d) >= 0;

        void News()
        {
            for (int k = 0; k < mind.News.Count; k++)
            {
                var n = mind.News[k];
                if (n.Did == CrabDid.Took) { if (!Take(n.Number)) mind.Missed(n.Crab); continue; }
                float yaw = Hash.Unit(Hash.Mix(sea.Plan.Seed, (uint)(n.Number * 7 + n.Slot))) * 360f; sea.Lay(n.Number, new Vector3(n.At.x, sea.Plan.Shape.Height(n.At.x, n.At.y), n.At.y), yaw);
            }
            mind.News.Clear();
        }

        /// Off the raft. Nobody sees the thing itself until it lies somewhere again: what the crab holds up is only its picture.
        static bool Take(int number)
        {
            ItemObject it = null; var live = ItemSpawner.Live; for (int i = 0; i < live.Count; i++) if (live[i] != null && live[i].Number == number && live[i].Aboard) it = live[i];
            if (it == null || Raft.Current == null || !Net.Duo.Snatch(number)) return false;
            Raft.Current.GiveUp(it); it.gameObject.SetActive(false); return true;
        }

        // ------------------------------------------------------------ every PC, every frame

        internal void Show(float dt)
        {
            if (places == null || dt <= 0f) return; asked -= dt; var me = Links.Player;
            for (int i = 0; i < shown.Length; i++)
            {
                var s = State(i); var c = shown[i]; var l = sea.Plan.Island.ToLocal(s.At); var isle = sea.Island.transform;
                var at = isle.TransformPoint(new Vector3(l.x, sea.Plan.Shape.Height(l.x, l.y), l.y)); var up = isle.TransformDirection(sea.Plan.Shape.Normal(l.x, l.y));
                bool jump = !c.Any || s.Phase == LegCrabPhase.Buried || (at - c.At).sqrMagnitude > 4f; var gone = jump ? Vector3.zero : at - c.At;
                float pace = Vector3.Dot(gone, Quaternion.Euler(0f, s.Heading, 0f) * Vector3.right) / dt; if (Mathf.Abs(pace) > 0.05f) pace = Mathf.Sign(pace) * gone.magnitude / dt;
                c.Along = jump ? 0f : Mathf.Lerp(c.Along, Mathf.Clamp(pace, -6f, 6f), 1f - Mathf.Exp(-16f * dt)); c.At = at; c.Yaw = s.Heading; bool had = c.Any; c.Any = s.Phase != LegCrabPhase.Buried;
                if (c.Any != had && (at - (me?.Transform != null ? me.Transform.position : at)).sqrMagnitude < 900f) { Fx.Puff(at + Vector3.up * 0.1f, 0.35f, new Color(0.86f, 0.78f, 0.6f, 0.5f)); Sfx.PlayAt("crab_dig", at, 0.6f); }
                Load(c, s, dt); c.Body.Show(s.Phase, c.Has > 0, at, up, s.Heading, c.Along, dt); Steps(c, dt);
                c.Prompt.Words = s.Carries > 0 ? "Get it back" : Food ? "Catch it" : "Shoo it off";
            }
        }

        /// The patter of its feet, at their pace.
        static void Steps(Shown c, float dt)
        {
            if (!c.Any || (c.Track += Mathf.Abs(c.Along) * dt) < 0.55f) return; c.Track = 0f; Sfx.PlayAt("crab_step", c.At, Mathf.Clamp01(0.25f + 0.1f * Mathf.Abs(c.Along)));
        }

        void Load(Shown c, in LegCrab s, float dt)
        {
            if (s.Carries != c.Has)
            {
                if (c.Load != null) { Object.Destroy(c.Load); c.Load = null; }
                c.Has = s.Carries; var d = c.Has > 0 ? ItemCatalog.Numbered(c.Has - 1) : null; if (d == null) return;
                c.Load = Art.Spawn(d == ItemCatalog.Log ? "isle_driftwood" : "item_" + d.Id, c.Body.Load, d.Bounds, d.Tint, new Vector3(0f, d.Bounds.y * 0.5f, 0f)); c.Flown = 0f;
                // From where it stood on the raft, up and over into its claws.
                c.From = c.At + Vector3.up * 0.7f; var live = ItemSpawner.Live; for (int i = 0; i < live.Count; i++) if (live[i] != null && live[i].Number == c.Has - 1 && (live[i].transform.position - c.At).sqrMagnitude < 25f) c.From = live[i].transform.position;
                Sfx.PlayAt("grab", c.At, 0.8f);
            }
            // On the friend's PC the thing itself is still about, in nobody's hands. It is made anew where the crab lets go of it.
            if (c.Has > 0 && !sea.Leg.Leads) { var live = ItemSpawner.Live; for (int i = 0; i < live.Count; i++) { var it = live[i]; if (it != null && it.Number == c.Has - 1 && it.Held && !it.Aboard && !Net.Duo.FriendHolds(it.Number) && !(CaptainHands.Own?.Has(it) ?? false) && it.gameObject.activeSelf) it.gameObject.SetActive(false); } }
            if (c.Load == null) return; c.Flown = Mathf.Min(1f, c.Flown + dt / Flight); float k = Mathf.SmoothStep(0f, 1f, c.Flown);
            var def = ItemCatalog.Numbered(c.Has - 1); bool flat = def.Bounds.z < 0.2f && def.Bounds.y > 0.6f; // on its back
            var to = c.Body.Load.TransformPoint(flat ? new Vector3(0f, def.Bounds.z * 0.5f, def.Bounds.y * 0.5f) : Vector3.zero);
            c.Load.transform.SetPositionAndRotation(Vector3.Lerp(c.From, to, k) + Vector3.up * (1.2f * k * (1f - k)), c.Body.Load.rotation * (flat ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity));
        }
    }
}
