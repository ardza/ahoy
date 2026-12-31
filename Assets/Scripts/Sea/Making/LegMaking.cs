using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// Making things by hand, in the world. Every PC finds out what its own captain could make with what is in their hands and what lies by them (Fits); whoever
    /// leads looks again when it is asked for, uses the parts up and gives what comes of them. What can be made: Crafts. There only while LegMore.Making is on.
    /// </summary>
    public sealed class LegMaking
    {
        /// How far off a part may lie, from the captain's feet; how far off the friend may stand with one; and how near to something that burns.
        const float Reach = 1.7f, MateReach = 2f, FlameReach = 2.2f, Slack = 0.9f;
        /// Seconds the torch burns, and until its branch lies there again. / The same for vines a rope was made of: soon, as a raft of logs wants two ropes. Never before anybody's eyes.
        public const float TorchBurns = 300f; const float GrowsAgain = 240f, VinesAgain = 45f, Unseen = 7f; const int VinePlaces = ItemCatalog.Vines + 3;

        readonly LegSea sea; readonly RigShow show;
        struct Near { public ItemObject It; public bool Hand; public float Far; }
        readonly List<Near> near = new List<Near>(24); readonly List<ItemObject> parts = new List<ItemObject>(4), best = new List<ItemObject>(4);
        /// While Craft.Done runs: the numbers of the parts, in the order of Craft.Parts. -1 for fire.
        public readonly List<int> Using = new List<int>(4);

        readonly Flotsam flotsam; internal void Lost(List<int> numbers) => flotsam.Lost(numbers);
        internal LegMaking(LegSea s) { sea = s; flotsam = new Flotsam(s); show = new RigShow(s); }
        internal void End() => show.End();

        internal static IPlayer Who(int who) => who == 0 ? Links.Player : Net.Duo.Friend;
        internal static ItemObject Find(int number) { var live = ItemSpawner.Live; for (int i = 0; i < live.Count; i++) if (live[i] != null && live[i].Number == number && live[i].gameObject.activeInHierarchy) return live[i]; return null; }
        ref RaftRigs Rigs => ref sea.State.Rigs;

        // ------------------------------------------------------------ what fits

        /// Whose hands or pockets it is in: 0 the host or a lone captain, 1 the guest, -1 nobody's.
        internal static int Holder(ItemObject it)
        {
            if (!it.Held) return -1; if (!Net.Duo.On) return CaptainHands.Own != null && CaptainHands.Own.Has(it) ? 0 : -1;
            var all = Net.Duo.World.Things; return it.Number < all.Length && all[it.Number].Place == Net.Place.Held ? all[it.Number].Who : -1;
        }

        /// A number for a new one of these that isn't about, or -1. Never one of the ship's own.
        internal static int Free(string id) { for (int n = ItemCatalog.HooksNumber; n < ItemCatalog.Numbers; n++) if (ItemCatalog.Numbered(n).Id == id && Find(n) == null) return n; return -1; }

        /// slack: how much further it may be, where a line lies between the asking and the doing.
        void Gather(IPlayer p, int who, float slack)
        {
            near.Clear(); var at = p.Transform.position; var ahead = p.Transform.forward * 0.7f; var raft = Raft.Current; bool aboard = raft != null && raft.Contains(at, 0.4f); var live = ItemSpawner.Live;
            for (int i = 0; i < live.Count; i++)
            {
                var it = live[i]; if (it == null || it.Number < 0 || !it.gameObject.activeInHierarchy || sea.Emptying(it.Number)) continue;
                int holder = Holder(it); if (holder == who) { near.Add(new Near { It = it, Hand = it.Def.Size != ItemSize.Pocket }); continue; }
                if (it.Held && holder < 0 || it.Aboard && !aboard || !it.Held && !it.Aboard && sea.Fire != null && sea.Fire.Holds(it.Number)) continue;
                var d = it.transform.position - at; float up = d.y; d.y = 0f; if (Mathf.Abs(up) > 1.7f || d.magnitude > (holder >= 0 ? MateReach : Reach) + it.Def.Bounds.x * 0.3f + slack) continue;
                near.Add(new Near { It = it, Far = holder >= 0 ? 0.1f : 0.2f + (d - ahead).magnitude }); // what the friend holds comes before what lies about
            }
        }

        /// Something burns within arm's reach: the fire, or a lantern or a torch that can be seen to burn.
        internal bool Flame(IPlayer p)
        {
            if (p == null || p.Transform == null) return false; var at = p.Transform.position;
            if (sea.Fire != null && sea.State.FireLit && (sea.Fire.World(Vector3.zero) - at).sqrMagnitude < FlameReach * FlameReach) return true;
            foreach (var i in ItemSpawner.Live) if (i != null && i.Lit && ItemCatalog.Burns(i.Def.Id) && i.gameObject.activeInHierarchy && (i.transform.position - at).sqrMagnitude < FlameReach * FlameReach) return true; return false;
        }

        bool Match(Craft c, IPlayer p, bool aboard, out float far)
        {
            far = 0f; parts.Clear(); if (c.Told || c.Where == CraftPlace.Raft && !aboard || c.Where == CraftPlace.Ashore && aboard) return false; bool hand = false; if (c.Bare) { foreach (var n in near) if (n.Hand) return false; return c.Can == null || c.Can(sea, p); }
            foreach (var part in c.Parts)
            {
                if (part == "fire") { if (!Flame(p)) return false; parts.Add(null); continue; }
                int pick = -1; for (int i = 0; i < near.Count; i++) { var n = near[i]; if (Craft.Is(part, n.It.Def.Id) && !parts.Contains(n.It) && (pick < 0 || n.Far < near[pick].Far || n.Far == near[pick].Far && n.Hand && !near[pick].Hand)) pick = i; }
                if (pick < 0) return false; parts.Add(near[pick].It); hand |= near[pick].Hand; far = Mathf.Max(far, near[pick].Far);
            }
            return hand && (c.Gives == null || Free(c.Gives) >= 0) && (c.Can == null || c.Can(sea, p));
        }

        /// What whoever this is could make right here, or -1. Of more than one, the one with the most parts, and then the one whose parts are nearest to where they face. other: what the hands would turn to.
        internal int Fits(IPlayer p, int who, out Vector3 other)
        {
            other = default; int found = -1, most = 0; float nearest = 0f; if (p == null || p.Transform == null || p.InWater) return -1;
            Gather(p, who, 0f); var raft = Raft.Current; bool aboard = raft != null && raft.Contains(p.Transform.position, 0.4f);
            for (int i = 0; i < Crafts.All.Length; i++)
            {
                var c = Crafts.All[i]; int rank = c.Parts.Length + (c.First ? 8 : 0); if (rank < most || Occupied(c) || !Match(c, p, aboard, out float far) || rank == most && far >= nearest) continue;
                found = i; most = rank; nearest = far; best.Clear(); best.AddRange(parts);
            }
            if (found < 0) return -1; var chosen = Crafts.All[found]; if (chosen.At != null) { other = chosen.At(sea, p); return found; }
            other = p.Transform.position + p.Transform.forward * 0.4f + Vector3.up * 0.9f; foreach (var it in best) if (it != null && Holder(it) != who) other = it.transform.position + Vector3.up * (it.Def.Bounds.y * 0.5f);
            return found;
        }

        /// For the book: everything for it is in their hands or pockets, on the raft they stand on, or within a step or two. What is made at the fire, too.
        internal void Ready(IPlayer p, int who, bool[] into)
        {
            for (int i = 0; i < into.Length; i++) into[i] = false; if (p == null || p.Transform == null) return; Gather(p, who, 2.5f);
            for (int i = 0; i < Crafts.All.Length && i < into.Length; i++)
            {
                var c = Crafts.All[i]; parts.Clear(); bool all = !c.Bare && !Occupied(c);
                foreach (var part in c.Parts) { if (part == "fire") { all &= Flame(p); continue; } ItemObject it = null; foreach (var n in near) if (Craft.Is(part, n.It.Def.Id) && !parts.Contains(n.It)) { it = n.It; break; } if (it == null) { all = false; break; } parts.Add(it); }
                into[i] = all;
            }
        }

        internal float Seconds(int craft, IPlayer p) { var c = Crafts.All[craft]; return Mathf.Max(0.05f, c.Takes != null ? c.Takes(sea, p) : c.Seconds); }
        /// There is one already.
        bool Occupied(Craft c) { for (int k = 0; k < RaftRigs.Kinds; k++) if (Rigs.Has((RigKind)k) && RigCraft[k] == c.Id) return true; return false; }
        static readonly string[] RigCraft = { "rain_catcher", "float", "blanket_sail", "shark_lure" };

        /// Which of the things rigged up they stand at, with nothing in their hands, or -1.
        internal int Undoes(IPlayer p, out Vector3 at)
        {
            at = default; var raft = Raft.Current; if (raft == null || p == null || p.Transform == null || p.InWater || !raft.Contains(p.Transform.position, 0.4f)) return -1; int found = -1; float near_ = 1.05f;
            for (int k = 0; k < RaftRigs.Kinds; k++)
            {
                if (!Rigs.Has((RigKind)k)) continue; var w = Place((RigKind)k, raft); var d = w - p.Transform.position; d.y = 0f; float far = (d - p.Transform.forward * 0.4f).magnitude;
                if (far < near_) { near_ = far; found = k; at = w + Vector3.up * 0.6f; }
            }
            return found;
        }
        Vector3 Place(RigKind k, Raft raft) { if (k != RigKind.Catcher) return raft.transform.TransformPoint(RaftRigs.Place(k)); var b = Find(Rigs.Part(k, 1)); return b != null ? b.transform.position : Vector3.up * -999f; }

        // ------------------------------------------------------------ whoever leads

        Voyage V => sea.Leg.Voyage; float torch; readonly List<(int Number, float In)> grows = new List<(int, float)>();

        /// True: that was for here, whether anything came of it or not.
        internal bool Keeps(in LegAsk a, int who)
        {
            if (a.Deed == LegDeed.Make) { Make(a.Which, who); return true; }
            if (a.Deed != LegDeed.TakeDown) return false;
            var p = Who(who); var raft = Raft.Current; if (a.Which < RaftRigs.Kinds && p != null && p.Transform != null && raft != null && raft.Contains(p.Transform.position, 1.5f)) TakeDown((RigKind)a.Which); return true;
        }

        void Make(int n, int who)
        {
            var p = Who(who); if (n >= Crafts.All.Length || p == null || p.Transform == null || p.InWater) return; var c = Crafts.All[n]; var raft = Raft.Current;
            Gather(p, who, who == 0 ? 0f : Slack); if (Occupied(c) || !Match(c, p, raft != null && raft.Contains(p.Transform.position, who == 0 ? 0.4f : 1f), out _)) return;
            Using.Clear(); foreach (var it in parts) Using.Add(it != null ? it.Number : -1); var had = parts.ToArray(); if (c.Done != null && !c.Done(sea, who)) return;
            for (int i = 0; i < had.Length; i++) if (had[i] != null && !c.Kept(i) && had[i].gameObject.activeInHierarchy && (ReferenceEquals(Find(Using[i]), had[i]))) { if (c.Id == "torch") branch = Using[i]; if (c.Id == "rope") grows.Add((Using[i], VinesAgain)); sea.Gone(had[i]); }
            if (c.Gives != null) { int g = Free(c.Gives); if (c.Gives == "torch") torch = TorchBurns; Give(g, who); }
            Made(c.Id);
        }
        int branch = -1;

        /// Into the book, on both PCs. Whoever makes something in some other way says so here.
        internal void Made(string id) { int n = Crafts.Find(id); if (n >= 0) V.MadeNow |= 1u << n; }

        internal void Give(int number, int who)
        {
            var p = Who(who); var at = p.Transform.position + Vector3.up * 0.9f + p.Transform.forward * 0.5f; var it = ItemSpawner.Bring(number, at, p.Transform.rotation, sea.transform); if (it == null) return;
            if (!Net.Duo.Give(number, who)) { Net.Duo.WashUp(number, at, it.transform.rotation); return; }
            if (who == 0) CaptainHands.Own.Receive(it, LegSea.OnRaft);
        }

        /// The parts go into it. The barrel of the rain catcher stands with the cargo, under its cloth.
        internal bool Rig(RigKind k)
        {
            if (Rigs.Has(k)) return false; V.RigsNow.Put(k, Using[0], Using[1]);
            if (k == RigKind.Catcher) { var b = Find(Using[1]); if (b != null && !b.Aboard) { sea.Gone(b); Aboard(Using[1]); } Using[1] = -1; }
            return true;
        }

        internal void Aboard(int n)
        {
            var raft = Raft.Current; if (raft == null) return; var it = ItemSpawner.Bring(n, raft.transform.TransformPoint(new Vector3(0f, 0.6f, 0f)), raft.transform.rotation, sea.transform); if (it == null || it.Aboard) return;
            raft.Take(it); Net.Duo.Haul(n);
        }

        internal void TakeDown(RigKind k)
        {
            if (!Rigs.Has(k) || Raft.Current == null) return; int a = V.RigsNow.Part(k, 0), b = V.RigsNow.Part(k, 1); V.RigsNow.Put(k, -1, -1); sea.State.Rigs = V.RigsNow;
            if (a >= 0) Aboard(a); if (b >= 0 && k != RigKind.Catcher) Aboard(b);
        }

        /// The shark has had it.
        internal void BaitTaken() { V.RigsNow.Put(RigKind.Lure, -1, V.RigsNow.Part(RigKind.Lure, 1)); }

        /// Before the voyage steps.
        internal void Think(float dt)
        {
            flotsam.Think(dt);
            // Without its barrel there is only the cloth, which stays aboard.
            if (Rigs.Has(RigKind.Catcher)) { var b = Find(Rigs.Part(RigKind.Catcher, 1)); if (b == null || !b.Aboard) TakeDown(RigKind.Catcher); }
            foreach (var it in ItemSpawner.Live)
            {
                if (it == null || it.Def.Id != "torch" || !it.Lit) continue; if ((torch -= dt) > 0f) break;
                sea.Gone(it); if (branch >= 0) grows.Add((branch, GrowsAgain)); branch = -1; break;
            }
            for (int i = grows.Count - 1; i >= 0; i--)
            {
                var (n, left) = grows[i]; grows[i] = (n, left -= dt); if (left > 0f || sea.Leg.Shore == null || !sea.Leg.Shore.Ready) continue;
                bool vine = n >= ItemCatalog.FirstVine && n < ItemCatalog.FirstVine + ItemCatalog.Vines;
                if (vine && Find(n) == null && !LayAgain(n - ItemCatalog.FirstVine)) { grows[i] = (n, 2f); continue; }
                grows.RemoveAt(i); if (vine || Find(n) != null) continue; sea.Angling?.LayAgain(n);
            }
        }

        // ------------------------------------------------------------ vines

        int vines; List<Vector3> places;
        /// Whoever leads, a thing a frame, once it is known where one can walk. False when there is nothing left to do.
        internal bool LayOut() { if (vines >= ItemCatalog.Vines) return false; LayVine(vines++); return true; }
        void LayVine(int k) { places ??= Places(sea.Plan, sea.Leg.Shore); if (k < places.Count) PutVine(k, places[k]); }
        void PutVine(int k, Vector3 at) => sea.Lay(ItemCatalog.FirstVine + k, at, Hash.Unit(Hash.Mix(sea.Plan.Seed, 0x71E5u + (uint)k)) * 360f);
        /// In its old place, or the next one that is free with no captain beside it. False: there is none just now.
        bool LayAgain(int k)
        {
            places ??= Places(sea.Plan, sea.Leg.Shore);
            for (int i = 0; i < places.Count; i++)
            {
                var p = places[(k + i) % places.Count]; var at = sea.Island.transform.TransformPoint(p); bool free = true;
                for (int who = 0; who < 2; who++) { var c = Who(who); if (c != null && c.Transform != null && (c.Transform.position - at).sqrMagnitude < Unseen * Unseen) free = false; }
                for (int v = 0; v < ItemCatalog.Vines; v++) { var other = Find(ItemCatalog.FirstVine + v); if (other != null && (other.transform.position - at).sqrMagnitude < 2f) free = false; }
                if (free) { PutVine(k, p); return true; }
            }
            return false;
        }

        /// At another island vines hang elsewhere. Only what is used up from now on grows there.
        internal void Further() { places = null; flotsam.Further(); }

        /// Growth was cut down there: it is as good as any.
        internal void Fallen(Vector3 local)
        {
            if (!sea.Leg.Leads) return;
            for (int k = 0; k < ItemCatalog.Vines; k++) { int n = ItemCatalog.FirstVine + k; if (k >= vines || Find(n) != null) continue; grows.RemoveAll(g => g.Number == n); sea.Lay(n, local, 40f * k); return; }
        }

        /// Under the trees furthest from the landing that one can walk to: where it is thickest.
        internal static List<Vector3> Places(LegPlan plan, LegShore shore)
        {
            var s = plan.Shape; var got = new List<Vector3>(); var trees = new List<IslandProp>(); foreach (var p in s.Props) if (p.Name.Contains("tree") || p.Name.Contains("palm")) trees.Add(p);
            float Deep(IslandProp p) => (p.Name.Contains("tree") ? 40f : 0f) - new Vector2(p.At.x, p.At.z).magnitude; trees.Sort((a, b) => Deep(b).CompareTo(Deep(a)));
            for (float apart = 8f; got.Count < VinePlaces && apart > 0.5f; apart *= 0.5f)
                foreach (var t in trees)
                {
                    if (got.Count >= VinePlaces) break;
                    for (int k = 0; k < 10; k++) { float a = k * 137.5f * Mathf.Deg2Rad, r = 1.3f + 0.12f * k; if (LegAngling.Fits(plan, shore, got, t.At.x + Mathf.Sin(a) * r, t.At.z + Mathf.Cos(a) * r, apart)) break; }
                }
            for (int k = 0; got.Count < VinePlaces && k < 900; k++) { float a = k * 137.5f * Mathf.Deg2Rad, r = 3f + 0.03f * k; LegAngling.Fits(plan, shore, got, Mathf.Sin(a) * r, Mathf.Cos(a) * r, 2f); }
            return got;
        }

        // ------------------------------------------------------------ every frame, on every PC

        internal void Tick(float dt) { CraftBook.Learn(sea.State.Made); show.Tick(sea.State, dt); }
    }
}
