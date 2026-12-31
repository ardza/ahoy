using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The fire ashore, as things one can walk up to: wood that is laid and lit, food on the flat stones round it, a pot over it, and the beds
    /// the shellfish are taken from. What is where on it, and how far, the voyage keeps (VoyageFire); this moves the things. There only while
    /// LegMore.Fire is on. How it looks: FireShow.
    /// </summary>
    sealed class LegFire
    {
        /// What Grab would do now. One at a time, so that no two of them stand in each other's way.
        internal enum Job { None, Lay, Wood, Light, Cook, Pot, Eat, Shell }
        static readonly string[] Words = { "", "Lay a fire", "Put it on the fire", "Light the fire", "Cook it", "Put the pot on", "Eat", "" };
        /// How near the fire one has to stand, and how far apart two of them must be. / Seconds before driftwood that has burnt drifts in again.
        const float Near = 2.4f, Apart = 4f, DriftsIn = 240f;
        const int Logs = 5; static int FirstLog => ItemCatalog.All.Count;

        readonly LegSea sea; readonly FireShow show; readonly LegThing[] beds = new LegThing[FireState.Beds];
        float still, lighting, asked = -9f, now; int litFor = -1;

        internal LegFire(LegSea s)
        {
            sea = s; show = new FireShow(s);
            for (var j = Job.Lay; j <= Job.Eat; j++)
            {
                var job = j; if (j == Job.Light) { s.Thing(Words[(int)j], Point, Near, p => What(p) == Job.Light, null).Hold(Strike, () => Mathf.Clamp01(lighting / LightSeconds)); continue; }
                s.Thing(Words[(int)j], j == Job.Lay ? (System.Func<Vector3>)(() => Before(Links.Player) + Vector3.up * 0.4f) : Point, Near, p => What(p) == job, p => Press(p, job));
            }
            var spots = s.Plan.Shape.Spots;
            for (int i = 0; i < spots.Count; i++)
            {
                if (spots[i].Kind != SpotKind.Pools && spots[i].Kind != SpotKind.Oysters) continue; int bed = FireRules.BedOf(s.Plan.Shape, i, out var kind); if (bed < 0) continue;
                var at = s.Island.transform.TransformPoint(spots[i].At); show.Bed(bed, kind, spots[i].At);
                beds[bed] = s.Thing(kind == ShellKind.Oysters ? "Take oysters" : "Take mussels", () => at + Vector3.up * 0.45f, 2.2f, p => sea.State.Fire.GrowsOn(bed) > 0 && Rested, p => Gather(bed));
            }
        }

        internal void End() => show.End();
        /// It lies on the stones or hangs over the fire.
        internal bool Holds(int number) { if (!F.Laid) return false; if (F.Pot == number + 1) return true; for (int i = 0; i < FireState.Stones; i++) if (F.Thing(i) == number) return true; return false; }

        // ------------------------------------------------------------ this PC's captain

        ref FireState F => ref sea.State.Fire;
        internal Vector3 World(Vector3 local) => sea.Island.transform.TransformPoint(F.At + local);
        Vector3 Point() => World(Vector3.up * 0.55f);
        bool Rested => now - asked > 0.6f;
        static Vector3 Before(IPlayer p) => p == null || p.Transform == null ? Vector3.zero : p.Transform.position + p.Transform.forward * 0.95f;
        static bool By(IPlayer p, Vector3 at, float far) { var d = p.Transform.position - at; float up = d.y; d.y = 0f; return d.sqrMagnitude < far * far && Mathf.Abs(up) < 1.6f; }

        /// The first thing they carry that this is true of; what is in the hands comes first.
        static int Carried(System.Func<int, bool> is_)
        {
            var h = CaptainHands.Own; if (h == null) return -1;
            for (int pass = 0; pass < 2; pass++) for (int i = h.Count - 1; i >= 0; i--) { var it = h.ItemAt(i); if (it != null && it.Number >= 0 && h.SlotAt(i) == CarrySlot.Pocket == (pass == 1) && is_(it.Number)) return it.Number; }
            return -1;
        }
        internal static bool IsLog(int n) => ItemCatalog.Numbered(n)?.Id == "driftwood";
        static bool IsLimes(int n) => ItemCatalog.Numbered(n)?.Id == "limes";
        bool Sour => sea.Making != null && PotTakes && F.Stew > 0 && !F.Rich && F.StewFar < FireState.Done && sea.State.Net > 0 && Carried(IsLimes) >= 0;
        internal static bool IsPot(int n) => ItemCatalog.Numbered(n)?.Id == "pot";
        bool PotTakes => F.Pot != 0 && (F.StewIn == 0 || F.StewIn == F.Pot) && F.Stew < FireRules.MostStew;
        bool Raw(int n) => FireRules.Cooks(ItemCatalog.Numbered(n).Id) > 0f && !F.IsBlack(n) && !IsCooked(sea.State, n);
        bool Free { get { for (int i = 0; i < FireState.Stones; i++) if (F.Thing(i) < 0) return true; return false; } }

        internal static bool IsCooked(in LegState s, int number) { int f = ItemCatalog.FishSlot(number), k = ItemCatalog.ShellSlot(number); return f >= 0 ? s.Cooked(f) : k >= 0 && s.Fire.Cooked(k); }

        internal Job What(IPlayer p)
        {
            if (p == null || p.Transform == null || p.InWater || LegSea.OnRaft || !Rested) return Job.None; ref var s = ref sea.State;
            if (F.Laid && By(p, World(Vector3.zero), Near))
            {
                if (s.FireWood < FireRules.MostWood && Carried(IsLog) >= 0) return Job.Wood;
                if (!s.FireLit) return s.FireWood > 0 ? Job.Light : F.Pot == 0 && Carried(IsPot) >= 0 ? Job.Pot : Dinner(ref s);
                if (Carried(Raw) >= 0 && (PotTakes || Free)) return Job.Cook;
                if (Sour) return Job.Cook;
                if (F.Pot == 0 && Carried(IsPot) >= 0) return Job.Pot;
                return Dinner(ref s);
            }
            // Only where they have stopped, and nothing else lies there to be picked up.
            return !s.FireLit && still > 0.35f && Carried(IsLog) >= 0 && (!F.Laid || !By(p, World(Vector3.zero), Apart)) && Clear(p) && Fits(p, out _) ? Job.Lay : Job.None;
        }
        Job Dinner(ref LegState s) => F.Pot != 0 && F.Ready(F.Pot - 1) && s.Food < 0.97f && Captain.CanEat ? Job.Eat : Job.None;

        static bool Clear(IPlayer p) { foreach (var i in ItemSpawner.Live) if (i != null && !i.Held && !i.Aboard && i.Number >= 0 && i.gameObject.activeInHierarchy && !IsLog(i.Number) && (i.transform.position - p.Transform.position).sqrMagnitude < 2.6f) return false; return true; }

        /// Something of it is this near, in the island's own space.
        internal bool Is(Vector3 local, float far) => F.Laid && (F.At - local).sqrMagnitude < far * far;
        /// Where a fire laid by whoever stands there would be: a step before them, or as near to that as the ground allows.
        bool Fits(IPlayer p, out Vector3 local)
        {
            for (int k = 0; k < 3; k++) { local = sea.Island.transform.InverseTransformPoint(p.Transform.position + p.Transform.forward * (0.95f - 0.25f * k)); if (FireRules.Fits(sea.Plan.Shape, local)) return true; }
            local = default; return false;
        }

        internal void Press(IPlayer p, Job job)
        {
            int n = job == Job.Lay || job == Job.Wood ? Carried(IsLog) : job == Job.Pot ? Carried(IsPot) : job == Job.Cook ? Carried(Raw) is int raw && raw >= 0 ? raw : Sour ? Carried(IsLimes) : -1 : -1; asked = now;
            if (job == Job.Eat) { sea.Ask(LegDeed.Eat, 1); Captain.Instance.Eat(BodyAct.Eat, EatPose.Biscuit, World(FireRules.PotAt)); return; }
            if (n < 0) return; sea.Ask(LegDeed.Stack, n); Sfx.PlayAt("drop", job == Job.Lay ? Before(p) : World(Vector3.zero), 0.7f); Controls.Rumble(0.15f, 0.1f, 0.08f);
        }

        /// Fire from a lantern that burns takes at once. Without one it is two dry sticks, and patience.
        internal static bool Lamp { get { var h = CaptainHands.Own; if (h != null) for (int i = 0; i < h.Count; i++) { var it = h.ItemAt(i); if (it != null && ItemCatalog.Burns(it.Def.Id) && it.Lit) return true; } return false; } }
        float LightSeconds => Lamp ? FireRules.FromLamp : FireRules.ByHand;
        internal void Strike()
        {
            float was = lighting; if (litFor == Time.frameCount) return; if (litFor != Time.frameCount - 1) lighting = was = 0f; litFor = Time.frameCount; lighting += Time.deltaTime;
            if (Mathf.Floor(was / 0.6f) != Mathf.Floor(lighting / 0.6f)) { Sfx.PlayAt("fire_strike", World(Vector3.zero), 0.9f); if (lighting > LightSeconds * 0.5f) Fx.Puff(World(Vector3.up * 0.15f), 0.12f, new Color(0.8f, 0.78f, 0.75f, 0.35f)); }
            if (lighting < LightSeconds) return; lighting = 0f; asked = now; sea.Ask(LegDeed.Light);
        }

        internal void Gather(int bed) { asked = now; sea.Ask(LegDeed.Spot, bed | 15 << 4); Sfx.PlayAt("grab", beds[bed].PromptPoint, 0.8f); Controls.Rumble(0.1f, 0.2f, 0.08f); }

        /// For the Use button: something of the sea's in their hands or a pocket, or the pot with the stew in it. Raw oysters want opening first.
        internal static bool CanEat(in LegState s, ItemObject thing, bool inHand)
        {
            var g = LegSea.Current; if (g == null || g.Fire == null || thing == null || (s.More & LegMore.Fire) == 0 || s.Food >= (inHand ? UseRules.Full : UseRules.Wanting)) return false;
            if (ItemCatalog.ShellSlot(thing.Number) < 0 && !IsPot(thing.Number) || IsPot(thing.Number) && !inHand) return false;
            return s.Fire.Left(thing.Number) > 0 && (!g.Fire.Shut(thing.Number) || Carried(IsBlade) >= 0 || g.Fire.StoneBy(Links.Player));
        }
        /// A raw oyster, hunger, and nothing to open it with: they try it with their hands and teeth.
        internal static bool WontOpen(in LegState s, ItemObject thing) { var f = LegSea.Current?.Fire; return f != null && thing != null && (s.More & LegMore.Fire) != 0 && s.Food < UseRules.Full && f.Shut(thing.Number) && s.Fire.Left(thing.Number) > 0 && !CanEat(s, thing, true); }
        bool Shut(int n) { int k = ItemCatalog.ShellSlot(n); return k >= 0 && ItemCatalog.ShellKindOf(k) == ShellKind.Oysters && !F.Cooked(k) && !F.IsBlack(n); }
        static bool IsBlade(int n) { switch (ItemCatalog.Numbered(n)?.Id) { case "cutlass": case "hammer": case "saw": case "shovel": return true; default: return false; } }

        /// Something hard to crack them on: a boulder, the rock they grew on, or the stones round the fire.
        bool StoneBy(IPlayer p)
        {
            if (p == null || p.Transform == null || p.InWater) return false; if (F.Laid && By(p, World(Vector3.zero), Near)) return true;
            var l = sea.Island.transform.InverseTransformPoint(p.Transform.position); var at = new Vector2(l.x, l.z); var shape = sea.Plan.Shape;
            foreach (var o in shape.Spots) if (o.Kind == SpotKind.Oysters && Chart2.Dist(new Vector2(o.At.x, o.At.z), at) < 3f) return true;
            foreach (var o in shape.Props) if ((o.Name.StartsWith("isle_boulder", System.StringComparison.Ordinal) || o.Name == "isle_stones") && Chart2.Dist(new Vector2(o.At.x, o.At.z), at) < 2f + 0.75f * o.Scale) return true;
            return false;
        }

        // ------------------------------------------------------------ whoever leads

        Voyage V => sea.Leg.Voyage;
        /// Things that lie fast on the stones or over the fire: which, and where in the world. The pot is the last of them.
        readonly int[] fast = { -1, -1, -1, -1, -1 }; readonly Vector3[] spot = new Vector3[FireState.Stones + 1];
        readonly List<float> drifting = new List<float>(); int laidOut; List<Vector3> beach;

        static ItemObject Find(int number) { var live = ItemSpawner.Live; for (int i = 0; i < live.Count; i++) if (live[i] != null && live[i].Number == number && live[i].gameObject.activeInHierarchy) return live[i]; return null; }
        static bool Has(ItemObject it, int who) => it != null && (who == 0 ? CaptainHands.Own != null && CaptainHands.Own.Has(it) : Net.Duo.FriendHolds(it.Number));
        static IPlayer Who(int who) => who == 0 ? Links.Player : Net.Duo.Friend;

        /// Out of whoever's hands it is in, and out of the world.
        static void Gone(ItemObject it) { CaptainHands.Own?.Slip(it); Net.Duo.Burn(it.Number); it.Held = false; ItemSpawner.Sink(it); }

        /// True: that was for the fire, whether anything came of it or not.
        internal bool Keeps(in LegAsk a, int who)
        {
            if (a.Deed == LegDeed.Stack) { Stack(a.Which, who); return true; }
            if (a.Deed == LegDeed.Light) { var p = Who(who); if (p != null && p.Transform != null && F.Laid && By(p, World(Vector3.zero), Near + 1f)) { if (V.Kindle()) sea.Making?.Made("fire"); } return true; }
            if (a.Deed == LegDeed.Eat && a.Which == 1) { var p = Who(who); if (p != null && p.Transform != null && F.Pot != 0 && F.Ready(F.Pot - 1) && By(p, World(Vector3.zero), Near + 1f)) V.Serve(who); return true; }
            if (a.Deed == LegDeed.Spot && a.Which >> 4 == 15) { Take(a.Which & 15, who); return true; }
            if (a.Deed != LegDeed.UseHeld || !Shut(a.Which)) return false;
            // Raw oysters: something to open them with, or it isn't a meal yet.
            if (StoneBy(Who(who))) return false; if (who == 0) return Carried(IsBlade) < 0;
            for (int n = 0; n < ItemCatalog.Numbers; n++) if (IsBlade(n) && Net.Duo.FriendHolds(n)) return false; return true;
        }

        void Stack(int n, int who)
        {
            var it = Find(n); var p = Who(who); if (!Has(it, who) || p == null || p.Transform == null || p.InWater) return; bool there = F.Laid && By(p, World(Vector3.zero), Near + 1f);
            if (IsLog(n))
            {
                if (there) { if (V.AddWood()) Gone(it); return; }
                if (sea.State.FireLit || F.Laid && By(p, World(Vector3.zero), Near) || !Fits(p, out var at)) return;
                // An old one that doesn't burn is given up for the new: its wood lies there again, and whatever was on it.
                int wood = sea.State.FireWood; var old = F.At; bool had = F.Laid; for (int i = 0; i < fast.Length; i++) Loose(i);
                if (!V.LayFire(at)) return; Gone(it); V.Tell(ref sea.State);
                for (int k = 0; had && k < wood; k++) { int l = FreeLog(); if (l >= 0) sea.Lay(l, old + new Vector3(0.45f * (k - 1), 0f, 0.3f * (k % 2)), 25f * k); }
                return;
            }
            if (!there) return;
            if (IsLimes(n)) { if (sea.Making != null && V.LimesIn() && V.LimesLeft == 0) Gone(it); return; }
            if (IsPot(n)) { if (!V.PutPot(n)) return; Gone(it); Put(FireState.Stones, n, FireRules.PotAt); return; }
            if (V.PotTakes && (F.Pot != 0) && V.IntoPot(n)) { Gone(it); return; }
            int s = V.FreeStone(); if (s < 0 || !V.PutOn(s, n)) return; Gone(it); Put(s, n, FireRules.Stone(s));
        }

        /// Laid down there for good, until somebody takes it.
        void Put(int place, int n, Vector3 local)
        {
            var at = World(local); var rot = sea.Island.transform.rotation * Quaternion.Euler(0f, place * 90f + 90f, 0f); var it = ItemSpawner.Bring(n, at, rot, sea.transform); if (it == null) return;
            it.Body.constraints = RigidbodyConstraints.FreezeAll; Net.Duo.WashUp(n, at, rot); fast[place] = n; spot[place] = at;
        }
        void Loose(int place) { if (fast[place] < 0) return; var it = Find(fast[place]); if (it != null) it.Body.constraints = RigidbodyConstraints.None; fast[place] = -1; if (place < FireState.Stones) V.TakeOff(place); else V.TakePot(); }

        void Take(int bed, int who)
        {
            var spots = sea.Plan.Shape.Spots; int at = -1; var kind = ShellKind.Oysters; for (int i = 0; i < spots.Count && at < 0; i++) if ((spots[i].Kind == SpotKind.Pools || spots[i].Kind == SpotKind.Oysters) && FireRules.BedOf(sea.Plan.Shape, i, out var k) == bed) { at = i; kind = k; }
            var p = Who(who); if (at < 0 || F.GrowsOn(bed) == 0 || p == null || p.Transform == null || (p.Transform.position - sea.Island.transform.TransformPoint(spots[at].At)).sqrMagnitude > 20f) return;
            int n = Spare(kind); if (n >= 0 && V.Gather(bed)) Give(n, who);
        }

        /// A number for a new one: one that isn't about, or else one that lies there and nobody wants. -1 while everybody has their hands or the raft full of them.
        internal int Spare(ShellKind kind)
        {
            int first = ItemCatalog.FirstShell + (int)kind * 2; for (int i = 0; i < 2; i++) if (Find(first + i) == null) return first + i;
            for (int i = 0; i < 2; i++) { var it = Find(first + i); if (it.Held || it.Aboard || System.Array.IndexOf(fast, first + i) >= 0) continue; Gone(it); return first + i; }
            return -1;
        }

        /// Fresh from the sea into somebody's hands, or at their feet. For the crabs too, once somebody has caught one.
        internal void Give(int number, int who)
        {
            var p = Who(who); if (p == null || p.Transform == null) return; V.Fresh(number); V.Tell(ref sea.State);
            var at = p.Transform.position + Vector3.up * 0.9f + p.Transform.forward * 0.5f; var it = ItemSpawner.Bring(number, at, p.Transform.rotation, sea.transform); if (it == null) return;
            if (!Net.Duo.Give(number, who)) { Net.Duo.WashUp(number, at, it.transform.rotation); return; }
            if (who == 0) CaptainHands.Own.Receive(it, LegSea.OnRaft);
        }

        /// A piece of driftwood comes in on the tide after so many seconds, if one is still missing by then.
        internal void DriftIn(float seconds) => drifting.Add(seconds);
        internal static int FreeLog() { for (int k = 0; k < Logs; k++) if (Find(FirstLog + k) == null) return FirstLog + k; return -1; }

        /// Before the voyage steps.
        internal void Think(float dt)
        {
            // Taken off again, by whoever: from then on it is a thing like any other.
            for (int i = 0; i < fast.Length; i++) { if (fast[i] < 0) continue; var it = Find(fast[i]); if (it == null || it.Held || it.Aboard || (it.transform.position - spot[i]).sqrMagnitude > 0.09f) Loose(i); }
            for (int k = V.Ashes(); k > 0; k--) drifting.Add(DriftsIn);
            for (int k = drifting.Count - 1; k >= 0; k--)
            {
                if ((drifting[k] -= dt) > 0f || beach == null || beach.Count == 0) continue; drifting.RemoveAt(k); int n = FreeLog(); if (n < 0) continue;
                for (int t = 0; t < beach.Count; t++) { var at = beach[(laidOut + t) % beach.Count]; if (Taken(at)) continue; laidOut += t + 1; sea.Lay(n, at, 70f * n); break; }
            }
        }
        bool Taken(Vector3 local) { var w = sea.Island.transform.TransformPoint(local); foreach (var i in ItemSpawner.Live) if (i != null && !i.Held && !i.Aboard && i.gameObject.activeInHierarchy && (i.transform.position - w).sqrMagnitude < 4f) return true; return F.Laid && (World(Vector3.zero) - w).sqrMagnitude < 9f; }

        /// The driftwood at first, a piece a frame. False when there is nothing left to do.
        internal bool LayOut() { beach ??= Beach(sea.Plan, sea.Leg.Shore); if (laidOut >= (sea.Plan.AtSecond ? 4 : Logs) || laidOut >= beach.Count) return false; int k = laidOut++; sea.Lay(FirstLog + k, beach[k], Hash.Unit(Hash.Mix(sea.Plan.Seed, 0xF17Eu + (uint)k)) * 360f); return true; }

        /// Along the tide line, where one can walk: the first ones not far from the landing, the rest all round. In the island's own space.
        internal static List<Vector3> Beach(LegPlan plan, LegShore shore)
        {
            var s = plan.Shape; var got = new List<Vector3>(); float from = Mathf.Atan2(s.Landing.x, s.Landing.y);
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < 40 && got.Count < 9; k++)
                {
                    float a = from + (k % 2 == 0 ? 1f : -1f) * (0.16f + 0.155f * (k / 2)) + pass * 0.07f; var way = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                    for (float r = s.Extent; r > 4f; r -= 0.5f)
                    {
                        float x = way.x * r, z = way.y * r, h = s.Height(x, z); if (h < 0.5f) continue; if (h > 1.6f) break;
                        if (s.Slope(x, z) > 15f || !shore.Reached(x, z) || s.Blocks(x, z, 1.2f) || Crowded(s, shore, got, new Vector2(x, z))) continue;
                        got.Add(new Vector3(x, h, z)); break;
                    }
                }
            return got;
        }
        static bool Crowded(IslandShape s, LegShore shore, List<Vector3> got, Vector2 at)
        {
            foreach (var p in s.Props) { float t = LegShore.Thick(p); if (t > 0f && Chart2.Dist(new Vector2(p.At.x, p.At.z), at) < t + 1f) return true; }
            foreach (var p in s.Spots) if (Chart2.Dist(new Vector2(p.At.x, p.At.z), at) < 2.5f) return true;
            foreach (var o in shore.Washed) if (Chart2.Dist(new Vector2(o.At.x, o.At.z), at) < 2f) return true;
            foreach (var o in got) if (Chart2.Dist(new Vector2(o.x, o.z), at) < 7f) return true; return false;
        }

        // ------------------------------------------------------------ every frame, on every PC

        internal void Tick(float dt)
        {
            now += dt; var p = Links.Player; still = p != null && p.Velocity.sqrMagnitude < 0.3f ? still + dt : 0f;
            show.Tick(sea.State, dt);
        }
    }
}
