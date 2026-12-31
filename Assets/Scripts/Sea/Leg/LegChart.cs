using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The map one draws oneself. Charcoal out of a fire that has burned down, and sailcloth or bark to draw on; what comes of the two is in Crafts. Whoever
    /// leads sees to the drawing: it grows by what can be seen from where the map is carried, whoever carries it. The sheet stays with the voyage, so it is as it
    /// was left when they come back. How it looks: ChartShow.
    /// </summary>
    sealed class LegChart
    {
        /// Which, for LegDeed.Chart.
        internal const int Charcoal = 0, Bark = 1, Take = 2;
        const float LookEvery = 0.3f, TreeReach = 1.3f, FriendReach = 2f;

        readonly LegSea sea; readonly ChartEye eye; readonly ChartShow show; readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();
        IslandChart own; float look, asked = -9f, now; int treeFrame = -1; Vector3 tree;

        internal LegChart(LegSea s)
        {
            sea = s; eye = new ChartEye(s.Plan.Shape); show = new ChartShow(s, eye);
            s.Thing("Take charcoal", () => s.Fire.World(Vector3.up * 0.3f), 2.2f, p => CharcoalHere(p), p => Press(p, Charcoal));
            s.Thing("Take bark", () => tree, TreeReach + 0.4f, p => BarkHere(p), p => Press(p, Bark));
            s.Thing("Take the map", () => Held(out var at) ? at : Vector3.zero, FriendReach, p => Rested && !p.InWater && Held(out _), p => Press(p, Take));
        }
        internal void End() => show.End();

        /// The sheet as this PC knows it, or null as long as nobody has begun one.
        internal IslandChart Sheet { get { var c = sea.Leg.Leads ? own : Net.Duo.Chart; return c != null && c.Island == sea.Plan.Seed ? c : null; } } // the word of a new island may be here before the island, or after it
        /// At another island: the sheet is turned over, and its back is empty. There is no way back to the first yet.
        internal void TurnOver(LegChart was) { if (was?.own != null) own = new IslandChart(sea.Plan.Seed, was.own.Bark); }
        internal ChartEye Eye => eye;

        bool Rested => now - asked > 0.6f;
        static ItemObject Find(int number) { var live = ItemSpawner.Live; for (int i = 0; i < live.Count; i++) if (live[i] != null && live[i].Number == number && live[i].gameObject.activeInHierarchy) return live[i]; return null; }
        static bool Wanted(int number) => Find(number) == null && Find(ItemCatalog.MapNumber) == null;
        static IPlayer Who(int who) => who == 0 ? Links.Player : Net.Duo.Friend;

        /// Burned down, with nothing on it that somebody still wants to do.
        bool Burnt => sea.Fire != null && sea.State.Fire.Laid && !sea.State.FireLit && sea.State.FireWood == 0;
        bool CharcoalHere(IPlayer p) => Rested && !p.InWater && Burnt && Wanted(ItemCatalog.CharcoalNumber) && sea.Fire.What(p) == LegFire.Job.None;
        bool BarkHere(IPlayer p) => Rested && !p.InWater && !LegSea.OnRaft && Wanted(ItemCatalog.BarkNumber) && Tree(p);

        /// One of the giant trees within reach; tree is then the place on its trunk before them.
        bool Tree(IPlayer p)
        {
            if (treeFrame == Time.frameCount) return tree != default; treeFrame = Time.frameCount; tree = default; return ByTree(p, TreeReach, out tree);
        }
        bool ByTree(IPlayer p, float reach, out Vector3 at)
        {
            at = default; var l = sea.Island.transform.InverseTransformPoint(p.Transform.position);
            foreach (var o in sea.Plan.Shape.Props)
            {
                if (o.Name != "isle_old_tree") continue; float r = IslandShape.Post(o); var d = new Vector2(l.x - o.At.x, l.z - o.At.z); float far = Mathf.Sqrt(d.x * d.x + d.y * d.y); if (far > r + reach || Mathf.Abs(l.y - o.At.y) > 2f) continue;
                d = far > 0.01f ? d * (r / far) : new Vector2(0f, r); at = sea.Island.transform.TransformPoint(new Vector3(o.At.x + d.x, l.y + 1.2f, o.At.z + d.y)); return true;
            }
            return false;
        }

        /// The friend holds it open. at: where it is.
        static bool Held(out Vector3 at) { var f = Net.Duo.Friend; at = default; if (f == null || !f.Reads) return false; at = f.Transform.position + f.Transform.forward * 0.4f + Vector3.up * 1.15f; return true; }

        internal void Press(IPlayer p, int what)
        {
            asked = now; sea.Ask(LegDeed.Chart, what); var at = what == Charcoal ? sea.Fire.World(Vector3.up * 0.1f) : what == Bark ? tree : p.Transform.position + Vector3.up;
            Sfx.PlayAt("grab", at, 0.8f); Controls.Rumble(0.1f, 0.2f, 0.08f); if (what != Take) Fx.Puff(at, 0.2f, what == Charcoal ? new Color(0.2f, 0.19f, 0.18f, 0.4f) : new Color(0.6f, 0.45f, 0.3f, 0.35f));
        }
        /// For the tests: what there is to be had here.
        internal bool Offers(IPlayer p, int what) => what == Charcoal ? CharcoalHere(p) : what == Bark ? BarkHere(p) : Rested && Held(out var at) && (at - p.Transform.position).sqrMagnitude < 9f;

        // ------------------------------------------------------------ whoever leads

        internal bool Keeps(in LegAsk a, int who)
        {
            if (a.Deed != LegDeed.Chart) return false; var p = Who(who); if (p == null || p.Transform == null || p.InWater) return true;
            if (a.Which == Charcoal) { var d = Burnt ? sea.Fire.World(Vector3.zero) - p.Transform.position : Vector3.one * 99f; d.y = 0f; if (d.sqrMagnitude < 3.4f * 3.4f && Wanted(ItemCatalog.CharcoalNumber)) Give(ItemCatalog.CharcoalNumber, who); }
            else if (a.Which == Bark) { if (Wanted(ItemCatalog.BarkNumber) && ByTree(p, TreeReach + 1f, out _)) Give(ItemCatalog.BarkNumber, who); }
            else if (a.Which == Take) Pass(who);
            return true;
        }

        /// Out of the other's hands and into theirs, if the other holds it open and is near enough.
        void Pass(int to)
        {
            var it = Find(ItemCatalog.MapNumber); var a = Who(0); var b = Who(1); if (it == null || a == null || b == null || a.Transform == null || b.Transform == null || (a.Transform.position - b.Transform.position).sqrMagnitude > 12f) return;
            if (to == 0 ? !Net.Duo.Friend.Reads || !Net.Duo.FriendHolds(it.Number) : !Captain.Reading || !CaptainHands.Own.Has(it)) return;
            sea.Gone(it); Give(it.Number, to);
        }

        internal void Give(int number, int who)
        {
            var p = Who(who); var at = p.Transform.position + Vector3.up * 0.9f + p.Transform.forward * 0.5f; var it = ItemSpawner.Bring(number, at, p.Transform.rotation, sea.transform); if (it == null) return;
            if (!Net.Duo.Give(number, who)) { Net.Duo.WashUp(number, at, it.transform.rotation); return; }
            if (who == 0) CaptainHands.Own.Receive(it, LegSea.OnRaft);
        }

        /// Charcoal has been put to one or the other. One that was lost is drawn anew from memory.
        internal bool Begin(int sheet)
        {
            bool bark = sheet == ItemCatalog.BarkNumber; if (bark) { var it = Find(sheet); if (it != null) sea.Gone(it); }
            var was = own; own = new IslandChart(sea.Plan.Seed, bark); if (was != null) { for (int i = 0; i < IslandChart.Bytes; i++) own.Add(i, was[i]); own.Marks(was.Found, was.RaftX, was.RaftZ); }
            look = 0f; return true;
        }

        internal void Think(float dt)
        {
            if (own == null) return; clock.Restart(); if (!eye.Work(clock, 0.6)) return;
            if ((look -= dt) <= 0f)
            {
                look = LookEvery; var it = Find(ItemCatalog.MapNumber); int who = it == null || !it.Held ? -1 : CaptainHands.Own != null && CaptainHands.Own.Has(it) ? 0 : Net.Duo.FriendHolds(it.Number) ? 1 : -1; var p = who < 0 ? null : Who(who);
                if (p != null && p.Transform != null)
                {
                    var root = sea.Island.transform; float? glass = null; if (who == 0 ? Captain.Spying : Net.Duo.Friend.Spies) { var way = root.InverseTransformDirection(Quaternion.Euler(0f, who == 0 ? Captain.LookYaw : Net.Duo.Friend.LookYaw, 0f) * Vector3.forward); glass = Chart2.Heading(new Vector2(way.x, way.z)); }
                    Vector2? raft = null; if (Raft.Current != null) { var r = root.InverseTransformPoint(Raft.Current.transform.position); raft = new Vector2(r.x, r.z); }
                    eye.Look(own, root.InverseTransformPoint(p.Transform.position), glass, raft);
                }
            }
            Net.Duo.ShowChart(own);
        }

        // ------------------------------------------------------------ every frame, on every PC

        internal void Tick(float dt) { now += dt; show.Tick(Sheet, Find(ItemCatalog.MapNumber), dt); }
    }
}
