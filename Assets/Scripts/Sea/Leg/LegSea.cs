using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The first leg in the world: steps it, or follows the host's, and puts the raft, the island and what floats where the rules say.
    /// Lives from the moment they set sail until a restart or the menu. RunDirector ticks it, before the raft and the captain move.
    /// </summary>
    public sealed class LegSea : MonoBehaviour
    {
        public static LegSea Current { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Current = null;

        public Leg Leg { get; private set; }
        public LegPlan Plan => Leg.Plan;
        public ref LegState State => ref Leg.State;
        public IslandView Island { get; private set; }

        /// Longest time spent building land in one frame, in milliseconds: at first behind the dip between scenes, and after that.
        const double HiddenMs = 7.0, BuildMs = 2.0;
        const float Swell = 0.42f, Sheltered = 0.15f;

        LegState word; LegAsk mine; readonly Queue<LegAsk> asked = new Queue<LegAsk>();
        readonly Stopwatch clock = new Stopwatch(); float age, last0, last1, reach = LegPlan.ArmReach; bool wasAground;
        readonly Floater[] floaters = new Floater[LegState.MostPieces]; readonly List<Object> made = new List<Object>();

        // ------------------------------------------------------------ beginning and end

        /// Alone or as host. haul: ids aboard; left: ids that went down with her.
        public static LegSea Lead(uint seed, IEnumerable<string> haul, IEnumerable<string> left, IEnumerable<string> crew, LegMore more = LegMore.None, RaftWear wear = default)
        {
            seed = seed & LegPlan.Proper | (OpenSea.SailOn ? LegPlan.GoesOn : 0u); var leg = Leg.Lead(seed, haul, left, crew, more, wear); if (Trying.Ashore) { leg.Voyage.Nearly(); leg.Voyage.Tell(ref leg.State); }
            return Open(leg);
        }
        /// Guest, once the first word has come.
        public static LegSea Follow(in LegState first) => Open(Leg.Follow(first));

        /// While the haul is being counted: everything that will be seen out there.
        public static void Prepare() { PrepareMore(OpenSea.Alone | OpenSea.ForTwo); Art.Ahead("isle_palm", "isle_palm_bent", "isle_boulder", "isle_boulder_b", "isle_boulder_c", "isle_bush", "isle_fern", "isle_fruit_bush", "isle_fruit", "isle_fruit_bitten", "isle_spring", "isle_driftwood", "sea_cask", "sea_crate", "sea_plank", "item_oar"); }
        static void PrepareMore(LegMore m) { if ((m & LegMore.Fire) != 0) FireShow.Ahead(); if ((m & LegMore.Crabs) != 0) CrabBody.Ahead(); if ((m & LegMore.Shark) != 0) SharkBody.Ahead(); if (IslandShape.Bigger) Art.Ahead("isle_jungle_tree", "isle_jungle_tree_b", "isle_jungle_tree_c", "isle_old_tree", "isle_bigleaf", "isle_tallgrass", "isle_tallgrass_b", "isle_tallgrass_c", "isle_trunk", "isle_oldhut", "isle_palm_low", "isle_stones"); if (IslandShape.Caves) Art.Ahead("isle_vines"); if ((m & LegMore.Fire) != 0) Art.Ahead("isle_fire_ring", "isle_fire_wood_1", "isle_fire_wood_2", "isle_fire_wood_3", "isle_fire_embers", "isle_stew", "isle_oyster_rock", "isle_mussel_rock", "item_oysters", "item_mussels", "item_crab"); if ((m & LegMore.Cairns) != 0) Art.Ahead("isle_cairn", "isle_cairn_dug", "isle_markstone", "isle_grass", "isle_chest", "isle_chest_open"); if ((m & LegMore.Making) != 0) Art.Ahead("item_branch", "item_rope", "item_barrel", "item_sailcloth"); }

        static LegSea Open(Leg leg)
        {
            if (Current != null) Current.End();
            var s = new GameObject("First leg").AddComponent<LegSea>(); Current = s;
            s.Leg = leg; s.word = LegState.New(); s.transform.position = leg.Plan.Origin;
            s.Island = IslandView.Create(leg.Plan.Island, leg.Plan.Shape, s.transform);
            for (int i = 0; i < leg.State.PieceCount; i++) s.floaters[i] = new Floater(s, i);
            foreach (var i in ItemSpawner.Live) if (i != null && i.Aboard && i.Number >= 0 && i.Number < s.stowed.Length) s.stowed[i.Number] = true;
            if ((leg.State.More & LegMore.Body) != 0) s.Body = new LegBody(s);
            if (leg.Plan.Other != null) s.other = IslandView.Create(leg.Plan.Other, leg.Plan.Chart.Shape(leg.Plan.Other), s.transform);
            if ((leg.State.More & LegMore.Shark) != 0) s.shark = new SharkRig(s);
            if (Fishing.Enabled) s.Angling = new LegAngling(s);
            if ((leg.State.More & LegMore.Making) != 0) s.Making = new LegMaking(s);
            if (leg.Leads) leg.Voyage.Beach = c => { var v = leg.Voyage; if (leg.Shore == null || !leg.Shore.Ready) return v.Shoreline(); var b = leg.Shore.BeachBy(leg.Plan.Island.ToLocal(c), new Vector2(1e5f, 0f)); return leg.Plan.Island.ToChart(b); };
            s.Settle();
            Look.StormOverride = 0f; Look.RainOverride = 0f; s.Weather(); Look.Cut();
            s.Put(true);
            return s;
        }

        // ------------------------------------------------------------ from one island to the next

        /// The one that can be seen from here, or null. / What there is to do on the island they are at now. / The plan all of that was made for.
        IslandView other; readonly List<LegThing> ashore = new List<LegThing>(); bool settling; LegPlan at;

        /// What belongs to the island: who walks about on it, its fire, and everything to be done there.
        void Settle()
        {
            settling = true; at = Plan;
            if ((State.More & LegMore.Crew) != 0) crew = new ShoreRig(this);
            if ((State.More & LegMore.Crabs) != 0) crabs = new CrabRig(this);
            if ((State.More & LegMore.Fire) != 0) Fire = new LegFire(this);
            if (Fire != null && Making != null && (State.More & LegMore.NoMap) == 0) { var was = Chart; Chart = new LegChart(this); Chart.TurnOver(was); }
            LayPrompts(); settling = false;
        }

        /// The second island takes over from the first, out on the water between them, and nothing is seen of it. Both stand where they stood, and what was left on the first stays there.
        void SailOn()
        {
            var was = Island; Island = other ?? IslandView.Create(Plan.Island, Plan.Shape, transform); other = was;
            crew?.End(); crabs?.End(); Fire?.End(); crew = null; crabs = null; Fire = null; if (Swing.Cuts == Cut) Swing.Cuts = null;
            foreach (var t in ashore) if (t != null) { t.gameObject.SetActive(false); Destroy(t.gameObject); }
            ashore.Clear(); bushes.Clear(); growths.Clear(); meadow = null; given = false; laid = 0; hut = null; cave = null; nooks = null; Angling?.Further(); Making?.Further();
            Chart?.End(); Body?.Further(); Settle();
        }

        /// It lies on the island they have left behind.
        internal bool LeftThere(Vector3 world) => Plan.OnOther(Plan.OnChart(world));

        /// Everything it made goes with it, and the sky is the ship's again.
        public void End()
        {
            if (Current == this) Current = null;
            if (Swing.Cuts == Cut) Swing.Cuts = null;
            crew?.End(); shark?.End(); crabs?.End(); marks.End(); harm?.End(); logs?.End(); if (hull != null) hull.Become(false, 0); Fire?.End(); Making?.End(); Chart?.End(); Body?.End(); if (wakes > 0f) { wakes = Dark = 0f; Links.Player?.ControlEnabled(true); }
            Look.StormOverride = Look.RainOverride = null; Look.SunOverride = null; Look.Cut();
            foreach (var f in floaters) f?.Drop();
            foreach (var o in made) if (o != null) Destroy(o);
            made.Clear(); gameObject.SetActive(false); Destroy(gameObject);
        }

        // ------------------------------------------------------------ what this captain does

        /// Held things, every frame.
        public void Row(bool aboard, bool paddling, int side, float push, float turn) { mine.Aboard = aboard; mine.Paddling = paddling; mine.Side = (sbyte)side; mine.Push = Body != null ? push * BodyRules.Strength(Body.Mine) : push; mine.Turn = turn; }
        /// Something asked for once.
        public void Ask(LegDeed deed, int which = 0) { if (asked.Count < 8) asked.Enqueue(new LegAsk { Deed = deed, Which = (byte)which }); }

        /// How far through the stroke this captain is, and how much of one it is.
        public float Stroke => Net.Duo.Me == 1 ? State.Stroke1 : State.Stroke0;

        // ------------------------------------------------------------ every frame

        public void Tick(float dt)
        {
            age += dt;
            var ask = mine; if (asked.Count > 0) { var a = asked.Dequeue(); ask.Deed = a.Deed; ask.Which = a.Which; }
            mine.Hold = LegHold.None; // said again every frame it goes on
            Net.Duo.Ask(ask);
            if (Leg.Leads)
            {
                // Pushing off waits until the crew are aboard.
                if (!Kept(ask, 0)) { if (Leg.Do(ask, 0)) Emptied(ask); }
                while (Net.Duo.FriendDeed(out var f)) if (!Kept(f, 1) && (f.Deed != LegDeed.UseHeld || Net.Duo.FriendHolds(f.Which)) && Leg.Do(f, 1)) Emptied(f);
                Clear(dt); Angling?.Tick(); Fire?.Think(dt); Making?.Think(dt); Chart?.Think(dt);
                var row = Net.Duo.FriendRow; crew?.Think(ask, row, dt); crabs?.Think(ask, row, dt);
                var pace = Leg.Voyage.DigPace; pace[0] = Shovel() ? ShovelDigs : 1f; pace[1] = Net.Duo.FriendHolds(ShovelNumber) ? ShovelDigs : 1f; if (Body != null) for (int i = 0; i < 2; i++) pace[i] *= BodyRules.Strength(Body.Now(i));
                if (State.Wears && hull != null) { Leg.Voyage.Laden = hull.Load; Leg.Voyage.People = People(false); }
                Leg.Voyage.Two = Net.Duo.FriendAtSea; Body?.Think(ask, row); Leg.Step(dt, ask, row); if (!ReferenceEquals(at, Plan)) SailOn(); shark?.Think(ask, row, dt);
                Net.Duo.ShowLeg(State);
            }
            else if (Net.Duo.Leg(ref word)) { Leg.Show(word); if (!ReferenceEquals(at, Plan)) SailOn(); }
            Put(false); Body?.Tick(dt);
            crew?.Show(dt); shark?.Show(dt); crabs?.Show(dt); if (State.Frame.Sort == RaftSort.Ship) marks.Show(State.Wear); if (State.Wears) Holds(dt); Fire?.Tick(dt); Making?.Tick(dt); Chart?.Tick(dt); Mend(dt);
            Weather();
            for (int i = 0; i < State.PieceCount; i++) floaters[i].Tick(dt);
            reach = Aboard("rope") ? LegPlan.RopeReach : State.Oar ? LegPlan.OarReach : LegPlan.ArmReach;
            if (Leg.Leads && Leg.Shore != null) LayOut();
            if (Leg.Leads) CountCargo();
            if (meadow != null) Meadow();
            for (int i = 0; i < bushes.Count; i++) bushes[i].Tick(dt);
            for (int i = 0; i < growths.Count; i++) growths[i].Tick(dt);
            Splashes();
            clock.Restart(); double ms = age < 0.35f ? HiddenMs : BuildMs; Island.Watch(0f); bool busy = Island.Work(clock, ms);
            if (other != null && !busy) { other.Watch(Plan.AtSecond ? 0f : Chart2.Dist(State.At, Plan.Other.At)); other.Work(clock, ms); }
        }

        /// Some asks are for whoever is about ashore, or for the shark.
        bool Kept(in LegAsk a, int who) => Body != null && Body.Keeps(a, who) || Making != null && Making.Keeps(a, who) || Chart != null && Chart.Keeps(a, who) || Fire != null && Fire.Keeps(a, who) || Angling != null && Angling.Keeps(a, who) || crabs != null && crabs.Keeps(a, who) || crew != null && crew.Keeps(a, who) || shark != null && shark.Keeps(a, who);

        // ------------------------------------------------------------ being hurt

        internal LegAngling Angling { get; private set; } internal LegFire Fire { get; private set; } public LegMaking Making { get; private set; } internal LegChart Chart { get; private set; }
        /// Hunger, falls, going down and being got up. Null while LegMore.Body is off: then a limp and a short dark is all there is.
        public LegBody Body { get; private set; }
        /// This captain helps the friend up, this frame.
        internal void Wakes(bool wet) => mine.Hold = wet ? LegHold.WakeWet : LegHold.Wake;
        SharkRig shark; readonly RaftMarks marks = new RaftMarks(); float wakes, lastFood = 1f;
        /// How this PC's captain is.
        public readonly LegHurt Hurt = new LegHurt();
        /// 0 .. 1: how dark it is for them, while they have gone down.
        public float Dark { get; private set; }

        /// The shark has them. from: which way it was swimming.
        internal void Bitten(Vector2 from)
        {
            var p = Links.Player; if (p == null || wakes > 0f) return;
            if (Body != null) { Sfx.PlayAt("splash_big", p.Transform.position, 1f); Body.Struck(Blow.Limp, HurtBy.Shark, new Vector3(from.x, 0.3f, from.y) * 3f); return; }
            var now = Hurt.Hurt(); Links.Shake(0.8f, p.Transform.position); Controls.Rumble(1f, 0.8f, 0.5f); Sfx.PlayAt("splash_big", p.Transform.position, 1f); Sfx.Bark("wren", "stumble");
            if (now == HurtNow.Limping) { p.Stumble(new Vector3(from.x, 0.3f, from.y) * 3f, 0.6f); return; }
            p.DropAll(); p.ControlEnabled(false); wakes = LegHurt.DarkSeconds;
        }

        void Mend(float dt)
        {
            var p = Links.Player; ref var s = ref State; if (p == null) return;
            if (Body == null && s.Food > lastFood + 0.1f) Hurt.Ate(); lastFood = s.Food;
            if (Body == null) Hurt.Step(dt, s.Food > 0.5f && s.Water > 0.5f, p.Velocity.sqrMagnitude < 0.2f || mine.Paddling);
            if (wakes <= 0f) { bool shut = Body != null && Body.Shut; Dark = Mathf.MoveTowards(Dark, shut ? 1f : 0f, dt * (shut ? 2.4f : 1.2f)); return; }
            // It goes dark, somebody pulls them in, and they come round on the raft, or on the beach if there is none.
            float half = LegHurt.DarkSeconds * 0.5f; bool before = wakes > half; wakes -= dt; Dark = Mathf.MoveTowards(Dark, 1f, dt * 1.6f);
            if (before && wakes <= half) p.Teleport(Raft.Current != null ? Raft.Current.transform.TransformPoint(new Vector3(0f, 0.05f, Net.Duo.Me == 0 ? 0.35f : -0.45f)) : Ashore(Net.Duo.Me == 0 ? 0.7f : -0.7f), p.Transform.eulerAngles.y);
            if (wakes <= 0f) { p.ControlEnabled(true); WakeWeak(); }
        }

        /// This PC's captain, already put where the sea has thrown them, comes round there weak, as after lying there alone. On each PC for its own. Nothing is taken from them for it.
        public void WakeWeak() => Body?.Washed();

        // ------------------------------------------------------------ how the raft holds

        System.Func<float, float> lies; RaftHarm harm; Raft hull; readonly List<ItemObject> spilt = new List<ItemObject>(); readonly List<int> lost = new List<int>();
        void Holds(float dt)
        {
            (harm ??= new RaftHarm(this)).Tick(State.Raft, State.Wear, dt); (logs ??= new LogRaft(this)).Tick(State.Frame, State.Wear, State.Raft, marks.Brought);
            int his = State.Raft.Pillow; CrewRig.Current?.Miss("pip", his >= 0 ? RaftState.LeakAt(his) : (Vector2?)null);
            if (!Leg.Leads) return; var v = Leg.Voyage; if (v.Timbers.PillowOut) { v.Timbers.PillowOut = false; PillowBack(); }
            if (v.ShedLogs > 0) { Shed(v.ShedLogs, v.ShedAt); v.ShedLogs = 0; }
        }
        LogRaft logs;
        /// Logs that belong to no raft any more lie on the sand there. Whoever leads.
        internal void Shed(int many, Vector2 chart)
        {
            var l = Plan.Island.ToLocal(chart); for (int k = 0; k < many; k++) { int n = LegFire.FreeLog(); if (n < 0) { Fire?.DriftIn(5f); continue; } float x = l.x + 0.7f * (k - 1), z = l.y + 0.4f * (k % 2); Lay(n, new Vector3(x, Plan.Shape.Height(x, z), z), 25f * k); }
        }

        /// The raft in the world becomes what the state says she is. True if that was a change.
        bool Become()
        {
            if (hull == null) hull = Raft.Current; if (hull == null || !State.Wears) return false; var f = State.Frame; if (!f.Any && !hull.IsGone) Down();
            if (!hull.Become(!f.Any, f.Logs)) return false; harm?.End(); marks.End(); return true;
        }

        /// She is gone, and all that lay on her. Whoever leads takes the things out of the world, and remembers which they were.
        void Down()
        {
            if (age > 0f) BreaksUp(); spilt.Clear(); if (Leg.Leads && age > 0f) for (int who = 0; who < 2; who++) Pockets(who, spilt); lost.Clear(); foreach (var it in spilt) { lost.Add(it.Number); Gone(it); } spilt.Clear(); hull.Spill(spilt);
            foreach (var it in spilt)
            {
                if (Leg.Leads && it.Number >= 0) { lost.Add(it.Number); Gone(it); continue; }
                hull.GiveUp(it); if (it.Number < 0) { it.Held = false; ItemSpawner.Sink(it); } // the friend's PC hears of the rest in a moment
            }
            if (!Leg.Leads || age <= 0f) return; var r = Leg.Voyage.RigsLost; for (int k = 0; k < RaftRigs.Kinds; k++) for (int i = 0; i < 2; i++) { int n = r.Part((RigKind)k, i); if (n >= 0 && !lost.Contains(n)) lost.Add(n); }
            if (Leg.Voyage.Timbers.PillowLost && !lost.Contains(PillowNumber)) lost.Add(PillowNumber); Making?.Lost(lost);
        }

        /// What was in the pockets of somebody who went down with her. Only what the hands hold on to comes ashore.
        void Pockets(int who, List<ItemObject> into)
        {
            var p = LegMaking.Who(who); if (p == null || p.Transform == null || !(who == 0 ? OnRaft : hull != null && !hull.IsGone && hull.Contains(p.Transform.position, 0.3f)) && Dry(p.Transform.position)) return;
            foreach (var it in ItemSpawner.Live) if (it != null && it.Number >= 0 && it.Held && it.Def.Size == ItemSize.Pocket && LegMaking.Holder(it) == who) into.Add(it);
        }

        bool Clear(Vector2 p) { foreach (var o in Plan.Shape.Props) { float t = LegShore.Thick(o); if (t > 0f && Chart2.Dist(new Vector2(o.At.x, o.At.z), p) < t + 0.45f) return false; } return Leg.Shore == null || !Leg.Shore.Ready || Leg.Shore.Reached(p.x, p.y); }
        /// On the beach where they come round, a step to one side.
        Vector3 Ashore(float aside)
        {
            // The place itself is clear; a step from it something may stand.
            var on = Plan.Island.ToLocal(State.At); var out_ = on.normalized; var l = on; float h = Plan.Shape.Height(on.x, on.y);
            for (int k = 0; k < 8; k++) { var d = Chart2.Dir(Chart2.Heading(new Vector2(out_.y, -out_.x) * aside) + 45f * ((k + 1) / 2) * (k % 2 == 0 ? 1f : -1f)); var p = on + d * Mathf.Abs(aside); if (Mathf.Abs(Plan.Shape.Height(p.x, p.y) - h) < 0.4f && Clear(p)) { l = p; break; } }
            return Island.transform.TransformPoint(new Vector3(l.x, Plan.Shape.Height(l.x, l.y) + 0.05f, l.y));
        }

        /// The sea has had her. It goes dark for whoever was with her, and they come round on the beach, limping, with what they had in their hands and nothing else.
        void BreaksUp()
        {
            var p = Links.Player; var at = Raft.Current != null ? Raft.Current.transform.position : Vector3.zero; Sfx.PlayAt("wood_crack", at, 1f); Sfx.PlayAt("splash_big", at, 1f); for (int i = 0; i < 4; i++) { var o = Random.insideUnitCircle * 1.4f; Fx.Splash(at + new Vector3(o.x, 0f, o.y), 1.6f); Fx.Debris(at + new Vector3(o.x, 0.2f, o.y), 1f); }
            if (p == null || !OnRaft && Dry(p.Transform.position)) return; // whoever is ashore only hears of it
            if (Body == null) Hurt.Hurt(); if (wakes > 0f) { wakes = LegHurt.DarkSeconds; return; }
            Links.Shake(1f, at); Controls.Rumble(1f, 1f, 0.7f); p.ControlEnabled(false); wakes = LegHurt.DarkSeconds;
        }

        /// The pillow is free again, and lies with the cargo, wet. Whoever leads.
        internal void PillowBack() { if (Making != null && Raft.Current != null && LegMaking.Find(PillowNumber) == null) Making.Aboard(PillowNumber); }
        static readonly int PillowNumber = ItemCatalog.All.FindIndex(d => d.Id == "pillow");

        /// This captain hauls at the dead shark, this frame.
        internal void HaulShark() => mine.Hold = LegHold.Haul;

        // An empty tin or net is no use to anyone: it goes once the last of it is eaten. Whoever leads sees to it.
        readonly List<(int Number, float In)> empty = new List<(int, float)>();
        void Emptied(in LegAsk a)
        {
            var d = a.Deed == LegDeed.UseHeld ? ItemCatalog.Numbered(a.Which) : null; if (d != null && (d.Id == "hardtack" || d.Id == "limes" || ItemCatalog.IsFish(d.Id) || ItemCatalog.ShellSlot(a.Which) >= 0) && State.Left(a.Which, d.Id) == 0) empty.Add((a.Which, EatPose.Seconds));
        }
        /// It has been finished, and is about to go.
        internal bool Emptying(int number) { foreach (var e in empty) if (e.Number == number) return true; return false; }
        void Clear(float dt)
        {
            for (int k = empty.Count - 1; k >= 0; k--)
            {
                var (n, left) = empty[k]; if ((left -= dt) > 0f) { empty[k] = (n, left); continue; }
                empty.RemoveAt(k); ItemObject it = null; foreach (var i in ItemSpawner.Live) if (i != null && i.Number == n) it = i;
                if (it == null || it.Aboard) continue;
                Net.Duo.Burn(n); it.Held = false; ItemSpawner.Sink(it);
            }
        }

        void Put(bool cut)
        {
            float off = Plan.Off(State.At);
            ShipMotion.OpenSea(Mathf.Lerp(Sheltered, Swell, Chart2.Smooth01((off - 1f) / 90f)));
            cut |= Become(); var raft = Raft.Current; if (raft == null) return;
            if (State.Wears) { raft.Lists = State.Raft.Lists(State.Wear); raft.Lies = lies ??= b => State.Raft.Lies(State.Frame.Board(b, hull.Load, People(false)), State.Wear); }
            if (State.Frame.Sort == RaftSort.Logs && State.Aground) { float low = Lay(out var rests); raft.Rests = rests; raft.Sail(Plan.World(State.At), State.Heading, true, low, cut); return; }
            raft.Rests = default; raft.Sail(Plan.World(State.At), State.Heading, State.Aground, Plan.Under(State.At, State.Heading), cut);
        }

        /// How the sand lies under a raft of logs, which follows it: its height in the middle, and which way it climbs.
        float Lay(out Vector2 rests)
        {
            Vector2 bow = Chart2.Dir(State.Heading), side = new Vector2(bow.y, -bow.x), h = RaftNow.Deck * 0.5f; float H(Vector2 c) { var l = Plan.Island.ToLocal(State.At + c); return Plan.Shape.Height(l.x, l.y); }
            float e = H(side * h.x), w = H(-side * h.x), n = H(bow * h.y), s = H(-bow * h.y); rests = new Vector2((e - w) / (2f * h.x), (n - s) / (2f * h.y)); return Mathf.Max(H(Vector2.zero), Mathf.Max((e + w) * 0.5f, (n + s) * 0.5f));
        }

        /// Everybody who has to find room on her, or only who sits and stands on her now.
        internal int People(bool all)
        {
            int n = 0; if (all) n = Net.Duo.On && Net.Duo.FriendAtSea ? 2 : 1; else { if (OnRaft) n++; if (Net.Duo.FriendAtSea && Net.Duo.Friend != null && hull != null && !hull.IsGone && hull.Contains(Net.Duo.Friend.transform.position, 0.1f)) n++; }
            var rig = CrewRig.Current; if (rig != null) for (int i = 0; i < rig.Count; i++) if (rig.Seat(i, out _) && (all || i >= State.Crew.Length || State.Crew[i].Phase == AshorePhase.Seated)) n++; return n;
        }

        /// A clear morning. The sun stands to one side of the way ahead and climbs a little.
        void Weather()
        {
            var flat = Chart2.Dir(Plan.Chart.FirstHeading + 112f); float up = Mathf.Lerp(0.36f, 0.75f, Mathf.Clamp01(State.Time / 900f));
            Look.SunOverride = new Vector3(flat.x, up, flat.y).normalized;
            if (Making != null) { float rain = Showers.At(State.Seed, State.Time); Look.RainOverride = rain * 0.6f; Look.StormOverride = rain * 0.2f; }
        }

        /// Height of the water here, waves and all.
        public float SeaAt(Vector3 world) => ShipMotion.SeaLevel + ShipMotion.WaveHeight(world.x, world.z, ShipMotion.SeaTime);

        /// Each blade going in, and her underside meeting the sand.
        void Splashes()
        {
            Blade(0, State.Stroke0, State.Effort0, ref last0); Blade(1, State.Stroke1, State.Effort1, ref last1);
            if (State.Aground && !wasAground) { Sfx.PlayAt("land_raft", Links.Raft != null ? Links.Raft.Transform.position : Vector3.zero, 0.5f); if (OnRaft) Links.Shake(0.15f, Raft.Current.transform.position); }
            wasAground = State.Aground;
        }

        void Blade(int who, float phase, float effort, ref float last)
        {
            bool dips = last < 0.08f != phase < 0.08f && phase < 0.5f && effort > 0.25f; last = phase;
            if (!dips || State.Aground) return;
            IPlayer p = who == Net.Duo.Me ? Links.Player : Net.Duo.Friend; if (p == null || p.Transform == null) return;
            // Where the blade, or the hand, goes in: out from the edge and towards the bow.
            var at = p.Transform.position + p.Transform.forward * (State.Oar ? 1.4f : 0.55f) + (Raft.Current != null ? Raft.Current.transform.forward * (State.Oar ? 0.9f : 0.3f) : Vector3.zero); at.y = SeaAt(at);
            Sfx.PlayAt("splash_small", at, 0.4f * effort);
            if (who == Net.Duo.Me) Controls.Rumble(0.10f * effort, 0.05f, 0.18f);
        }

        // ------------------------------------------------------------ things to use

        static bool Aboard(string id) { var c = Links.Raft?.Cargo; if (c != null) for (int i = 0; i < c.Count; i++) if (c[i].Id == id) return true; return false; }

        internal static bool OnRaft => Captain.Instance != null && Captain.Instance.OnRaft && Raft.Current != null;
        ShoreRig crew; CrabRig crabs;
        /// The crew's own map of where one can walk. wait: there will be one, but not yet.
        internal ShoreGround CrewGround(out bool wait) { wait = crew != null && CrewRig.Current != null; return crew?.Ground; }
        Transform water, food; float look; readonly List<LegFruit> bushes = new List<LegFruit>(); readonly List<LegGrowth> growths = new List<LegGrowth>();
        /// A blow of this captain's cutlass ashore.
        bool Cut(Vector3 from, Vector3 faces) { bool any = false; foreach (var g in growths) any |= g.Cut(from, faces); return any; }
        /// Where the friend last took a fruit.
        internal Vector3 PickedAt;

        void LayPrompts()
        {
            if ((State.More & LegMore.Cairns) != 0) meadow = new LegMeadow(this);
            bool fresh = false;
            for (int i = 0; i < Plan.Spots.Length; i++)
            {
                int n = i; var spot = Plan.Shape.Spots[Plan.Spots[i]]; if (spot.Kind == SpotKind.Wood) continue; // the driftwood is carried, once there's a fire to carry it to
                if (spot.Kind == SpotKind.Fruit) { bushes.Add(new LegFruit(this, n)); continue; }
                if (spot.Kind == SpotKind.Curtain) { growths.Add(new LegGrowth(this, n)); Swing.Cuts = Cut; continue; }
                if (fresh) continue; fresh = true; // once for all the fresh water there is
                Vector3 Water() { var q = Links.Player?.Transform; var l = q != null ? Island.transform.InverseTransformPoint(q.position) : spot.At; return Island.transform.TransformPoint(Plan.Shape.WaterBy(l.x, l.z)) + Vector3.up * 0.25f; }
                Thing("Fill the cask", () => Water() + Vector3.up * 0.25f, 2.3f, p => Using.Here && State.Cask < 8 && !p.InWater && Carries("water"), p => { var at = Water(); Ask(LegDeed.Spot, n | 1 << 4); Sfx.PlayAt("splash_small", at, 0.8f); Fx.Splash(at, 0.3f); });
                Thing("Drink", () => Water() + Vector3.up * 0.25f, 2.3f, p => State.Water < 0.97f && Captain.CanEat && !p.InWater, p => { var at = Water(); Ask(LegDeed.Spot, n); var to = p.Transform.position + Vector3.ClampMagnitude(at - p.Transform.position, 0.75f); to.y = at.y; Captain.Instance.Eat(BodyAct.Drink, EatPose.Spring, to); });
            }
            Thing("Drink", () => Stored(ref water, "water", "barrel", "sea_cask"), 1.5f, p => State.Water < 0.6f && State.Drinks > 0 && OnRaft && Captain.CanEat, p => { Ask(LegDeed.Drink); Captain.Instance.Eat(BodyAct.Drink, EatPose.Cask, Stored(ref water, "water", "barrel", "sea_cask")); });
            Thing("Eat", () => Stored(ref food, "hardtack", "limes", "sea_crate"), 1.5f, p => State.Food < 0.6f && State.Meals > 0 && OnRaft && Captain.CanEat, p => { Ask(LegDeed.Eat); Captain.Instance.Eat(BodyAct.Eat, EatPose.Biscuit, Stored(ref food, "hardtack", "limes", "sea_crate")); });
            LegThing push = null; push = Thing("Push off", ByTheSide, 1.5f, p => { if (!State.Aground || OnRaft || p.InWater || !State.Frame.Floats) return false; push.Words = Crowded ? "Not room for everyone yet" : "Push off"; return true; }, p => { if (Crowded) { Sfx.PlayAt("wood_creak", p.Transform.position, 0.7f); return; } Ask(LegDeed.PushOff); crew?.Asked(); Sfx.PlayAt("land_raft", p.Transform.position, 0.6f); Captain.Instance.ClimbAboard(); });
        }

        /// She floats, but there are more of them than she carries: she needs another log or two.
        bool Crowded => State.Wears && People(true) > State.Frame.Room;

        internal LegThing Thing(string words, System.Func<Vector3> at, float reach, System.Func<IPlayer, bool> can, System.Action<IPlayer> use)
        {
            var g = new GameObject(words); g.transform.SetParent(transform, false); var t = g.AddComponent<LegThing>(); t.Words = words; t.At = at; t.Reach = reach; t.Can = can; t.Did = use; if (settling) ashore.Add(t); return t;
        }

        static bool Carries(string id) { var h = Links.Player?.Held; if (h != null) foreach (var d in h) if (d != null && d.Id == id) return true; return false; }

        /// Where the food or the water stands on the raft.
        Vector3 Stored(ref Transform at, string a, string b, string c)
        {
            var raft = Raft.Current; if (raft == null) return Vector3.zero;
            if (at == null || (look -= Time.deltaTime) < 0f)
            {
                look = 1f; at = null;
                foreach (var i in raft.GetComponentsInChildren<ItemObject>()) if (i.Def != null && (i.Def.Id == a || at == null && (i.Def.Id == b || i.Def.Id == c))) at = i.transform;
            }
            return (at != null ? at.position : raft.transform.position) + Vector3.up * 0.5f;
        }

        /// The nearest place to put a shoulder to her.
        static Vector3 ByTheSide()
        {
            var raft = Raft.Current; var me = Links.Player; if (raft == null || me == null) return Vector3.zero;
            var l = raft.transform.InverseTransformPoint(me.Transform.position); var h = RaftNow.Deck * 0.5f;
            return raft.transform.TransformPoint(new Vector3(Mathf.Clamp(l.x, -h.x, h.x), 0.25f, Mathf.Clamp(l.z, -h.y, h.y)));
        }

        /// Swimming off for ever gets nobody anywhere: far from the island the water carries them back.
        public Vector3 Homeward(Vector3 at)
        {
            var here = Plan.OnChart(at); var off = here - Plan.Island.At; float d = off.magnitude, by = Plan.Other != null ? Plan.Other.Off(here) : 999f, keep = Plan.AtSecond ? LegPlan.NotBack : LegPlan.Arrives;
            if (by < keep) return new Vector3(-off.x, 0f, -off.y) * (Mathf.Min(7f, (keep - by) * 0.08f) / d); // nor to the other island without the raft
            if (d < 440f) return Vector3.zero;
            return new Vector3(-off.x, 0f, -off.y) * (Mathf.Min(7f, (d - 440f) * 0.2f) / d);
        }

        // ------------------------------------------------------------ one up, one down

        /// Bare hands do; with the shovel it goes three times as fast.
        const float ShovelDigs = 3f; static readonly int ShovelNumber = ItemCatalog.All.FindIndex(d => d.Id == "shovel");
        static bool Shovel() { var h = Links.Player?.Held; if (h != null) for (int i = 0; i < h.Count; i++) if (h[i].Id == "shovel") return true; return false; }
        LegMeadow meadow; bool given;

        void Meadow()
        {
            clock.Restart(); meadow.Tick(clock, age < 0.35f ? HiddenMs * 0.5 : 1.0, Time.deltaTime);
            // The host's PC, or a lone captain's, puts the thing in the chest once it is open.
            if (given || !meadow.Open || !Leg.Leads) return;
            given = true; int n = Leg.Voyage.InChest; if (n < 0) return;
            meadow.InChest(ItemCatalog.Numbered(n), out var pos, out var rot); if (ItemSpawner.Bring(n, pos, rot, transform) != null) Net.Duo.WashUp(n, pos, rot);
        }

        /// This captain digs at this cairn, this frame.
        internal void Dig(int n) { mine.Hold = LegHold.Dig; mine.At = (byte)n; }

        // ------------------------------------------------------------ what is washed up

        int laid; LegHut hut; LegCave cave; LegNooks nooks; readonly bool[] stowed = new bool[ItemCatalog.Numbers];

        /// The things from the ship, as soon as there is ground to lie on.
        void LayOut()
        {
            if (!Leg.Shore.Ready) { clock.Restart(); Leg.Shore.Work(clock, age < 0.35f ? HiddenMs : 1.0); return; } // most of it while the picture is still dark
            // One a frame, so that no frame is long.
            if (Island.Solid && laid < Leg.Shore.Washed.Count) { var a = Leg.Shore.Washed[laid++]; Lay(a.Number, a.At, a.Yaw); }
            else if (Island.Solid && Angling != null && !Angling.Laid) Angling.Lay();
            else if (Island.Solid && Fire != null && Fire.LayOut()) { }
            else if (Island.Solid && Making != null && Making.LayOut()) { }
            else if (Island.Solid && Plan.Shape.Kind == IslandKind.Wild) { if (!(hut ??= new LegHut(this)).Tick() && !(cave ??= new LegCave(this)).Tick()) (nooks ??= new LegNooks(this)).Tick(); }
        }

        internal void Lay(int number, Vector3 local, float yaw)
        {
            if (Plan.AtSecond) { var had = LegMaking.Find(number); if (had != null && (had.Aboard || had.Held)) return; } // they have brought it along
            var at = Island.transform.TransformPoint(local); var up = Island.transform.TransformDirection(Plan.Shape.Normal(local.x, local.z));
            ItemSpawner.Lie(ItemCatalog.Numbered(number), at, up, yaw, out var pos, out var rot);
            if (ItemSpawner.Bring(number, pos, rot, transform) != null) Net.Duo.WashUp(number, pos, rot);
        }

        /// The voyage goes by what really is on the raft, whoever put it there or took it off.
        void CountCargo()
        {
            var live = ItemSpawner.Live;
            for (int k = 0; k < live.Count; k++)
            {
                var i = live[k]; if (i == null || i.Number < 0 || i.Number >= stowed.Length || i.Aboard == stowed[i.Number]) continue;
                stowed[i.Number] = i.Aboard; if (i.Aboard) Leg.Voyage.Stow(i.Def.Id); else if (!Another(i)) Leg.Voyage.Unstow(i.Def.Id);
            }
        }

        /// Used up, wherever it is: out of whoever's hands, off the raft or off the ground, and out of the world. Whoever leads.
        internal void Gone(ItemObject it)
        {
            if (it.Aboard)
            {
                Raft.Current.GiveUp(it); Net.Duo.Snatch(it.Number); Net.Duo.Burn(it.Number); it.Aboard = false;
                if (it.Number >= 0 && it.Number < stowed.Length && stowed[it.Number]) { stowed[it.Number] = false; if (!Another(it)) Leg.Voyage.Unstow(it.Def.Id); }
            }
            else { CaptainHands.Own?.Slip(it); Net.Duo.Burn(it.Number); if (it.Number >= 0 && it.Number < stowed.Length && stowed[it.Number]) { stowed[it.Number] = false; if (!Another(it)) Leg.Voyage.Unstow(it.Def.Id); } }
            it.Held = false; ItemSpawner.Sink(it);
        }

        /// As good as new at this place. Whoever leads.
        internal void MendRaft(int place) { Leg.Voyage.WearNow[place] = WearStage.None; State.Wear[place] = WearStage.None; shark?.Mended(place); }

        /// A second one of the kind is still aboard, as with a blanket from the old hut.
        static bool Another(ItemObject i) { foreach (var o in ItemSpawner.Live) if (o != null && o != i && o.Aboard && o.Number >= 0 && o.Def.Id == i.Def.Id) return true; return false; }

        /// The way to the island from here, along the water.
        internal Vector3 Shoreward(Vector3 world) { var d = Plan.Island.At - Plan.OnChart(world); float l = d.magnitude; return l < 1f ? Vector3.zero : new Vector3(d.x / l, 0f, d.y / l); }

        /// Over sand that the sea hardly reaches.
        internal bool Dry(Vector3 world) { var l = Island.transform.InverseTransformPoint(world); return l.x * l.x + l.z * l.z < Plan.Island.Radius * Plan.Island.Radius && Plan.Shape.Height(l.x, l.z) > -0.1f; }

        /// Somebody on their feet can get at it, or it isn't by the water at all.
        internal bool AtHand(Vector3 world)
        {
            var l = Island.transform.InverseTransformPoint(world); if (Leg.Shore == null || !Leg.Shore.Ready || l.y > 1.3f || Plan.Shape.Under != null && Plan.Shape.Under.Holds(l, 1.5f) || Raft.Current != null && Raft.Current.Contains(world, 0f)) return true;
            for (int z = -2; z <= 2; z++) for (int x = -2; x <= 2; x++) if (x * x + z * z <= 4 && Leg.Shore.Reached(l.x + x, l.z + z)) return true;
            return false;
        }

        /// Under the sand.
        internal bool Buried(Vector3 world) { var l = Island.transform.InverseTransformPoint(world); return l.x * l.x + l.z * l.z < Plan.Island.Radius * Plan.Island.Radius && l.y < Plan.Shape.Height(l.x, l.z) - 0.7f && (Plan.Shape.Under == null || !Plan.Shape.Under.Holds(l, 1.5f)); }

        /// Nothing is lost out here: it's lying on the sand, at the nearest place to walk to. The host's PC, or a lone captain's, says where.
        internal void LayAshore(ItemObject i)
        {
            if (!Leg.Leads || Leg.Shore == null || !Leg.Shore.Ready || i.Held || i.Aboard) return;
            var from = i.transform.position; if (float.IsNaN(from.x + from.y + from.z)) from = Plan.World(State.At);
            var l = Island.transform.InverseTransformPoint(from); var r = Island.transform.InverseTransformPoint(Plan.World(State.At));
            var b = Leg.Shore.BeachBy(new Vector2(l.x, l.z), new Vector2(r.x, r.z)); var at = new Vector3(b.x, Plan.Shape.Height(b.x, b.y), b.y);
            ItemSpawner.Lie(i.Def, Island.transform.TransformPoint(at), Island.transform.TransformDirection(Plan.Shape.Normal(b.x, b.y)), Hash.Unit(Hash.Mix((uint)i.Number + 1u, (uint)(age * 10f))) * 360f, out var pos, out var rot);
            if (!i.Body.isKinematic) i.Body.linearVelocity = i.Body.angularVelocity = Vector3.zero;
            i.transform.SetPositionAndRotation(pos, rot); i.Body.position = pos; i.Body.rotation = rot; i.WetSince = -1f;
            Net.Duo.WashUp(i.Number, pos, rot);
        }

        // ------------------------------------------------------------ what floats

        static readonly ItemDef Cask = Def("sea_cask", "Cask", 0.55f, 0.6f, 0.7f, "8a5a34"), Crate = Def("sea_crate", "Crate", 0.6f, 0.55f, 0.75f, "a5794a"), Plank = Def("sea_plank", "Plank", 0.3f, 0.08f, 1.8f, "b88a56");
        static ItemDef Def(string id, string name, float x, float y, float z, string tint) { ColorUtility.TryParseHtmlString("#" + tint, out var c); return new ItemDef { Id = id, Name = name, Size = ItemSize.Small, Bounds = new Vector3(x, y, z), Tint = c, Use = "" }; }

        /// One thing on the water, until it's on the raft.
        sealed class Floater
        {
            readonly LegSea sea; readonly int n; readonly ItemDef def; readonly ItemObject item; readonly LegThing prompt; readonly int number = -1; Vector3 at; float pulled = -1f, waits; bool done;

            public Floater(LegSea s, int i)
            {
                sea = s; n = i; byte kind = s.State.Pieces[i].Kind;
                def = kind == LegPlan.Cask ? Cask : kind == LegPlan.Crate ? Crate : kind == LegPlan.Plank ? Plank : ItemCatalog.All[Mathf.Clamp(kind - LegPlan.FirstItem, 0, ItemCatalog.All.Count - 1)];
                bool own = kind < LegPlan.FirstItem; if (!own) number = kind - LegPlan.FirstItem; var g = new GameObject("afloat " + def.Id); g.transform.SetParent(s.transform, false);
                Art.Spawn(own ? def.Id : "item_" + def.Id, g.transform, def.Bounds, def.Tint, new Vector3(0f, def.Bounds.y * 0.5f, 0f));
                var body = g.AddComponent<Rigidbody>(); body.isKinematic = true; body.interpolation = RigidbodyInterpolation.None;
                item = g.AddComponent<ItemObject>(); item.Def = def; item.Body = body; item.Held = true; // not for the hands: it goes straight aboard
                Ride(0f);
                prompt = s.Thing(def.Name, () => (item != null ? item.transform.position : at) + Vector3.up * (def.Bounds.y + 0.2f), 2f, p => !done && s.State.Pieces[n].Bit == LegBit.Afloat && OnRaft, p => { s.Ask(LegDeed.Reach, n); Sfx.PlayAt("grab", p.Transform.position, 0.7f); });
                if (s.State.Pieces[i].Bit == LegBit.Aboard) Stow();
            }

            public void Tick(float dt)
            {
                if (done) { Hand(dt); return; }
                prompt.Reach = sea.reach;
                if (sea.State.Pieces[n].Bit == LegBit.Afloat) { Ride(dt); return; }
                // Drawn in over the water to her side, and then up.
                if (pulled < 0f) { pulled = 0f; Sfx.PlayAt("splash_small", at, 0.5f); }
                if (Raft.Current == null || sea.State.Pieces[n].Bit == LegBit.Gone) { done = true; Drop(); return; }
                pulled += dt; var raft = Raft.Current.transform; var h = RaftNow.Deck * 0.5f; var l = raft.InverseTransformPoint(at);
                var side = raft.TransformPoint(new Vector3(Mathf.Clamp(l.x, -h.x, h.x), 0f, Mathf.Clamp(l.z, -h.y, h.y))); side.y = at.y;
                at = Vector3.MoveTowards(at, side, Mathf.Min(6.5f, 1.5f + 9f * pulled) * dt); at.y = sea.SeaAt(at);
                item.transform.position = at - Vector3.up * (def.Bounds.y * 0.35f);
                if ((new Vector2(at.x, at.z) - new Vector2(side.x, side.z)).sqrMagnitude < 0.12f || pulled > 2.5f) { Sfx.PlayAt("splash_small", at, 0.6f); Stow(); }
            }

            void Ride(float dt)
            {
                float t = sea.State.Time; at = sea.Plan.World(sea.Plan.PieceAt(n, t)); at.y = sea.SeaAt(at);
                float ahead = sea.SeaAt(at + Vector3.forward * 0.5f), across = sea.SeaAt(at + Vector3.right * 0.5f);
                var up = new Vector3(at.y - across, 0.5f, at.y - ahead).normalized;
                bool cask = def == Cask; // on its side, rolling a little
                item.transform.SetPositionAndRotation(at - Vector3.up * (cask ? 0f : def.Bounds.y * 0.4f), Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, sea.Plan.PieceYaw(n, t), 0f) * (cask ? Quaternion.Euler(0f, 0f, 78f + 14f * Mathf.Sin(t * 0.9f + n)) : Quaternion.identity));
            }

            void Stow()
            {
                done = true; if (Raft.Current == null) return;
                if (number < 0) { item.Held = false; Raft.Current.Take(item); return; }
                // One of the ship's own things: from here on it is the real one, to be taken in hand like any other.
                waits = 4f; if (!sea.Leg.Leads) return; if (LegMaking.Find(number) != null) { waits = 0f; Drop(); return; } // there is only one of it, and somebody has it already
                var it = ItemSpawner.Bring(number, item.transform.position, item.transform.rotation, sea.transform); if (it != null) { Raft.Current.Take(it); Net.Duo.Haul(number); }
                Hand(0f);
            }

            /// The picture goes when the thing itself is there: on the friend's PC that is a moment later.
            void Hand(float dt)
            {
                if (waits <= 0f) return; waits -= dt; if (Raft.Current == null) { waits = 0f; Drop(); return; } bool there = waits <= 0f; var live = ItemSpawner.Live; for (int k = 0; k < live.Count && !there; k++) there = live[k] != null && live[k].Number == number && live[k].Aboard;
                if (there) { waits = 0f; Drop(); return; }
                var raft = Raft.Current.transform; item.transform.position = Vector3.MoveTowards(item.transform.position, raft.position + Vector3.up * 0.3f, dt * 3f);
            }

            public void Drop() { if (prompt != null) Destroy(prompt.gameObject); if (item != null) { item.gameObject.SetActive(false); Destroy(item.gameObject); } }
        }
    }

    /// A thing to use at sea or ashore, which needs no collider and says for itself from how far off it can be had.
    public sealed class LegThing : MonoBehaviour, IInteractable, IReachable
    {
        internal string Words; internal System.Func<Vector3> At; internal System.Func<IPlayer, bool> Can; internal System.Action<IPlayer> Did;
        public float Reach { get; internal set; }
        /// Whatever else there is to have right here comes first.
        internal bool Last;
        /// The button that does it.
        internal Act By = Act.Grab;
        public string Prompt => Words;
        public Vector3 PromptPoint => At();
        System.Action work; System.Func<float> done;
        /// Something that goes on for as long as Grab is held, and says itself how far along it is. It ends when it can no longer be used.
        internal void Hold(System.Action work, System.Func<float> done) { this.work = work; this.done = done; }
        public bool Goes => work != null;
        internal float Work() { work(); return done(); }
        public float HoldSeconds => Goes ? 1f : 0f;
        public bool CanUse(IPlayer p) => Can(p);
        public void Use(IPlayer p) => Did?.Invoke(p);
    }
}
