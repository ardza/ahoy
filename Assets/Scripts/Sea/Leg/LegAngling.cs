using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// Fishing in the world, as far as both PCs must agree on it: where the hooks and the branches lie, the pole made of them, which fish bites,
    /// and the fish itself once it is landed. The bite and the fight are the captain's own (CaptainFish). There only while Fishing is on.
    /// </summary>
    sealed class LegAngling
    {
        /// A fight this near the raft is noticed.
        public const float Noticed = 15f;
        readonly LegSea sea; readonly FishBook book; byte cast; FishWord own; bool friendHere;
        /// Numbers of the fish made so far, the oldest first.
        readonly List<int> made = new List<int>(); int laid; List<Vector3> places;

        internal LegAngling(LegSea s) { sea = s; if (s.Leg.Leads) book = new FishBook(s.Plan.Seed); }

        // ------------------------------------------------------------ this PC's captain

        /// The float has landed there. Gives back which cast it is.
        internal byte Out(Vector3 at)
        {
            cast++; var a = new FishAsk { Do = FishDo.Out, Cast = cast, At = sea.Plan.OnChart(at) }; own = default;
            if (book != null) own = Bites(0, a); else Net.Duo.AskFish(a); return cast;
        }
        /// What will bite on it, once that is known.
        internal bool Told(byte cast, out FishWord f) { if (book == null) return Net.Duo.FishTold(cast, out f); f = own; return f.Any && f.Cast == cast; }
        internal void In(byte cast) { if (book != null) book.In(0, cast); else Net.Duo.AskFish(new FishAsk { Do = FishDo.In, Cast = cast }); }
        internal void Landed(byte cast) { if (book != null) Land(0, cast); else Net.Duo.AskFish(new FishAsk { Do = FishDo.Landed, Cast = cast }); }

        // ------------------------------------------------------------ whoever leads

        internal void Tick()
        {
            if (book == null) return;
            while (Net.Duo.FriendFish(out var a))
                if (a.Do == FishDo.Out) Net.Duo.TellFish(Bites(1, a)); else if (a.Do == FishDo.In) book.In(1, a.Cast); else if (a.Do == FishDo.Landed) Land(1, a.Cast);
            bool here = Net.Duo.FriendAtSea; if (friendHere && !here) book.Free(1); friendHere = here;
        }

        /// How deep the water is there, and how far from the beach. Away from the island there is only deep water.
        internal static float Depth(Vector3 at, out float shore)
        {
            var sea = LegSea.Current; var l = sea.Island.transform.InverseTransformPoint(at); float r = sea.Plan.Shape.Extent, off = Mathf.Sqrt(l.x * l.x + l.z * l.z); shore = 100f; if (off > r) return 20f;
            float deep = -sea.Plan.Shape.Height(l.x, l.z); if (deep <= 0f) { shore = 0f; return deep; }
            for (float d = 2f; d <= 26f && d < off; d += 2f) if (sea.Plan.Shape.Height(l.x * (1f - d / off), l.z * (1f - d / off)) > 0f) { shore = d; break; }
            return deep;
        }

        FishWord Bites(int who, in FishAsk a)
        {
            var at = sea.Plan.World(a.At); float depth = Depth(at, out float shore); var raft = Links.Raft?.Transform; bool under = false;
            if (raft != null) { var d = raft.position - at; d.y = 0f; under = d.magnitude < 4f; }
            return book.Out(who, a.Cast, depth, shore, under);
        }

        void Land(int who, byte cast)
        {
            var kind = book.Landed(who, cast); if (kind == FishKind.None) return;
            int first = ItemCatalog.FirstFish + (kind == FishKind.Tunny ? 5 : kind == FishKind.Snapper ? 3 : 0), many = kind == FishKind.Tunny ? 1 : kind == FishKind.Snapper ? 2 : 3, n = -1;
            for (int i = 0; i < many && n < 0; i++) if (Find(first + i) == null) n = first + i;
            // As many about as there may be: the one that has lain longest goes, and one from the raft into the raft's food, so that nothing is lost.
            for (int k = 0; k < made.Count && n < 0; k++) { int m = made[k]; if (m < first || m >= first + many) continue; var it = Find(m); if (it.Aboard || it.Held) continue; Gone(it); n = m; }
            for (int k = 0; k < made.Count && n < 0; k++) { int m = made[k]; if (m < first || m >= first + many) continue; var it = Find(m); if (!it.Aboard) continue; sea.Leg.Voyage.Meat(sea.State.Helpings(ItemCatalog.FishSlot(m))); Gone(it); n = m; }
            if (n < 0) { sea.Leg.Voyage.Meat(FishRules.Helpings(kind, false)); return; } // everybody's hands are full of them
            made.Remove(n); made.Add(n); sea.Leg.Voyage.Caught(n, kind); Give(n, who);
        }

        /// Made there and then in somebody's hands.
        void Give(int number, int who)
        {
            var p = who == 0 ? Links.Player : Net.Duo.Friend; if (p == null || p.Transform == null) return;
            var at = p.Transform.position + Vector3.up * 0.9f + p.Transform.forward * 0.5f; var it = ItemSpawner.Bring(number, at, p.Transform.rotation, sea.transform); if (it == null) return;
            if (!Net.Duo.Give(number, who)) { Net.Duo.WashUp(number, at, it.transform.rotation); return; }
            // With no hand free it lies at their feet.
            if (who == 0) CaptainHands.Own.Receive(it, LegSea.OnRaft);
        }

        /// There, or in somebody's hands or on the raft.
        static ItemObject Find(int number) { var live = ItemSpawner.Live; for (int i = 0; i < live.Count; i++) if (live[i] != null && live[i].Number == number) return live[i]; return null; }

        void Gone(ItemObject it)
        {
            if (it.Aboard) { Raft.Current.GiveUp(it); if (!Net.Duo.Snatch(it.Number)) Net.Duo.Burn(it.Number); } else { CaptainHands.Own?.Slip(it); Net.Duo.Burn(it.Number); }
            it.Held = false; ItemSpawner.Sink(it);
        }

        /// A pole of the branch and the hooks, if whoever asks carries both. True: that was for here.
        internal bool Keeps(in LegAsk a, int who)
        {
            if (a.Deed != LegDeed.MakePole) return false;
            var hooks = Find(ItemCatalog.HooksNumber); var branch = a.Which >= ItemCatalog.FirstBranch && a.Which < ItemCatalog.PoleNumber ? Find(a.Which) : null;
            if (book == null || hooks == null || branch == null || Find(ItemCatalog.PoleNumber) != null || !Has(hooks, who) || !Has(branch, who)) return true;
            Gone(branch); Gone(hooks); Give(ItemCatalog.PoleNumber, who); sea.Making?.Made("pole"); return true;
        }
        static bool Has(ItemObject it, int who) => who == 0 ? CaptainHands.Own != null && CaptainHands.Own.Has(it) : Net.Duo.FriendHolds(it.Number);

        // ------------------------------------------------------------ what it is made of

        internal bool Laid => laid > ItemCatalog.Branches;
        /// Whoever leads, a thing a frame, once it is known where one can walk. The hooks on the sand if they aren't aboard: they always wash up.
        internal void Lay()
        {
            if (book == null || Laid) return;
            places ??= Places(sea.Plan, sea.Leg.Shore);
            int k = laid++, n = k < ItemCatalog.Branches ? ItemCatalog.FirstBranch + k : ItemCatalog.HooksNumber; if (k >= places.Count || k == ItemCatalog.Branches && Find(n) is ItemObject had && had.gameObject.activeInHierarchy && (had.Aboard || had.Held)) return;
            sea.Lay(n, places[k], Hash.Unit(Hash.Mix(sea.Plan.Seed, 0xB1Au + (uint)k)) * 360f);
        }

        /// At another island it is under other trees.
        internal void Further() => places = null;

        /// A branch that was used up lies where it first lay.
        internal void LayAgain(int n) { int k = n - ItemCatalog.FirstBranch; if (places == null && sea.Leg.Shore != null && sea.Leg.Shore.Ready) places = Places(sea.Plan, sea.Leg.Shore); if (places != null && k >= 0 && k < ItemCatalog.Branches && k < places.Count) sea.Lay(n, places[k], 90f * k); }

        /// Three branches, each under another tree and the nearest one first, and last the hooks, on the sand by the landing. In the island's own space.
        internal static List<Vector3> Places(LegPlan plan, LegShore shore)
        {
            var s = plan.Shape; var land = s.Landing; var got = new List<Vector3>(); var trees = new List<IslandProp>();
            foreach (var p in s.Props) if (p.Name == "isle_palm" || p.Name == "isle_palm_bent") trees.Add(p);
            trees.Sort((a, b) => Chart2.Dist(new Vector2(a.At.x, a.At.z), land).CompareTo(Chart2.Dist(new Vector2(b.At.x, b.At.z), land)));
            for (float apart = 9f; got.Count < ItemCatalog.Branches && apart > 0.5f; apart *= 0.5f)
                foreach (var t in trees)
                {
                    if (got.Count >= ItemCatalog.Branches) break;
                    for (int k = 0; k < 12; k++) { float a = k * 137.5f * Mathf.Deg2Rad, r = 1.4f + 0.1f * k; if (Fits(plan, shore, got, t.At.x + Mathf.Sin(a) * r, t.At.z + Mathf.Cos(a) * r, apart)) break; }
                }
            // An island without trees enough: anywhere near.
            for (int k = 0; got.Count < ItemCatalog.Branches && k < 900; k++) { float a = k * 137.5f * Mathf.Deg2Rad, r = 5f + 0.05f * k; Fits(plan, shore, got, land.x + Mathf.Sin(a) * r, land.y + Mathf.Cos(a) * r, 2f); }
            for (int k = 0; got.Count == ItemCatalog.Branches && k < 900; k++) { float a = k * 137.5f * Mathf.Deg2Rad, r = 5f + 0.03f * k; Fits(plan, shore, got, land.x + Mathf.Sin(a) * r, land.y + Mathf.Cos(a) * r, 2f); }
            return got;
        }

        /// Dry, level enough to lie on, clear of what stands there and of what else washed up, and somewhere one can walk to.
        internal static bool Fits(LegPlan plan, LegShore shore, List<Vector3> got, float x, float z, float apart)
        {
            var s = plan.Shape; float h = s.Height(x, z); if (h < 0.6f || s.Slope(x, z) > 16f || !shore.Reached(x, z) || s.Blocks(x, z, 1.1f)) return false; var here = new Vector2(x, z);
            foreach (var p in s.Props) { float t = LegShore.Thick(p); if (t > 0f && Chart2.Dist(new Vector2(p.At.x, p.At.z), here) < t + 0.6f) return false; }
            foreach (var p in s.Spots) if (p.Kind != SpotKind.Landing && Chart2.Dist(new Vector2(p.At.x, p.At.z), here) < 2.5f) return false;
            foreach (var o in shore.Washed) if (Chart2.Dist(new Vector2(o.At.x, o.At.z), here) < 2f) return false;
            foreach (var o in got) if (Chart2.Dist(new Vector2(o.x, o.z), here) < apart) return false;
            got.Add(new Vector3(x, h, z)); return true;
        }

        // ------------------------------------------------------------ the shark

        /// Somebody fights a fish near the raft: it brings the shark a little sooner.
        internal bool Splashing()
        {
            var raft = Links.Raft?.Transform; if (raft == null) return false; var me = Captain.Instance; var f = Net.Duo.Friend;
            return me != null && me.Fights && Near(raft, me.Float) || f != null && f.Fights(out var at) && Near(raft, at);
        }
        static bool Near(Transform raft, Vector3 at) { var d = raft.position - at; d.y = 0f; return d.sqrMagnitude < Noticed * Noticed; }
    }
}
