using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The first leg: the same voyage with most of the sea held off. Sharks, storms, night, tide, damage and everything that comes once
    /// live in Step; this steps only the raft, two easy needs, a few things afloat and one island. Nobody can die and she can't be lost.
    /// </summary>
    public sealed partial class Voyage
    {
        /// True for a first leg. Then only StepLeg may be called, never Step.
        public bool FirstLeg => leg != null;

        // Slow enough to start to matter about when the island comes near, and never so low that anyone suffers.
        const float LegWater = 540f, LegFood = 800f, LegLowest = 0.12f, LegDrinks = 12f;
        const float SandGives = 0.07f, ShoveSeconds = 1.8f, ShoveSpeed = 1.5f, Fence = 366f; // metres from the island's shore waters

        LegPlan leg; LegState sea; float shove, touched = -9f; int leftBehind = -1;

        public static Voyage ForLeg(LegPlan plan, IEnumerable<string> haul, IEnumerable<string> left, IEnumerable<string> crew, LegMore more = LegMore.None)
        {
            var v = new Voyage(plan.Chart) { leg = plan, sea = LegState.New() };
            foreach (var i in haul) { v.Stores.Add(new Loot(i)); v.on.Add(i); }
            if (crew != null) v.CrewAboard.AddRange(crew);
            // One thing they ran past in the minute. It floats, or it wouldn't be here. The Bell never comes back by itself.
            var out_ = new List<string>(); foreach (var i in left) if (i != "bell" && !Leavings.IsSinker(i) && ItemCatalog.Get(i) != null) out_.Add(i);
            out_.Sort(System.StringComparer.Ordinal);
            if (out_.Count > 0) v.leftBehind = ItemCatalog.All.FindIndex(d => d.Id == out_[(int)(Hash.Mix(plan.Seed, 0x1EFu) % (uint)out_.Count)]);

            foreach (var i in left) { int n = ItemCatalog.All.FindIndex(d => d.Id == i); if (n >= 0 && n != v.leftBehind && i != "bell" && !v.StillLeft.Contains(n)) v.StillLeft.Add(n); }
            if (plan.Other != null) v.PutBy(plan.Seed & LegPlan.Proper);
            v.sea.More = more; if ((more & LegMore.Body) != 0) { v.Bodies = new BodyMind(v.Body, new SeaBody()); v.sea.Bodies = v.Bodies.Now(); } if (v.sea.Wears) { v.Timbers = new RaftMind(plan.Seed); v.sea.Raft = v.Timbers.State; }
            if ((more & LegMore.Cairns) != 0) foreach (var i in Treasure) { int n = ItemCatalog.All.FindIndex(d => d.Id == i); if (v.StillLeft.Remove(n)) { v.InChest = n; break; } }
            // They saved all of those: then something else that can be carried off, so that nobody digs for nothing.
            if ((more & LegMore.Cairns) != 0 && v.InChest < 0) foreach (int n in v.StillLeft) if (ItemCatalog.All[n].Size == ItemSize.Small || ItemCatalog.All[n].Size == ItemSize.Pocket) { v.InChest = n; v.StillLeft.Remove(n); break; }

            v.sea.Seed = plan.Seed; v.sea.Heading = v.Nav.Heading = plan.Way;
            v.sea.PieceCount = (byte)plan.Afloat; v.sea.SpotCount = (byte)plan.Spots.Length;
            for (int i = 0; i < plan.Afloat; i++) v.sea.Pieces[i].Kind = plan.KindOf(i, v.leftBehind);
            for (int i = 0; i < plan.Spots.Length; i++) v.sea.Spots[i] = LegPlan.UsesOf(plan.Shape.Spots[plan.Spots[i]].Kind);
            v.BeginFire();
            return v;
        }

        /// How things are, for showing and for the other PC.
        public void Tell(ref LegState s)
        {
            sea.Time = Time; sea.Ride = Ride; sea.Oar = Has("oar"); sea.Food = Body.Food; sea.Water = Body.Water; if (Bodies != null) sea.Bodies = Bodies.Now();
            sea.Drinks = Few(Stores.Drinks); sea.Meals = Few(Stores.Meals + Stores.Limes); sea.Planks = Few(Stores.Boards); sea.Wood = Few(Stores.Wood);
            sea.Cask = Helpings("water"); sea.Tin = Helpings("hardtack"); sea.Net = Helpings("limes"); sea.Jug = Helpings("rum");
            s.CopyFrom(sea);
        }
        static byte Few(float n) => (byte)Mathf.Clamp(Mathf.FloorToInt(n), 0, 255);

        /// Numbers of what went down with the ship and hasn't turned up afloat. Not the Bell.
        internal readonly List<int> StillLeft = new List<int>();

        /// The thing in the chest, or -1. Of what was left behind, the first of these: worth the digging, and small enough to go in.
        public int InChest { get; private set; } = -1;
        static readonly string[] Treasure = { "hammer", "docbag", "spyglass", "lantern", "tar", "rum", "limes", "candlestick", "pot", "concertina", "hardtack", "spoon" };
        public const float DigSeconds = 4.5f;
        /// How much faster than with bare hands each captain digs now. Whoever leads knows what they hold.
        internal readonly float[] DigPace = { 1f, 1f };
        readonly float[] dug = new float[LegState.CairnCount];

        /// Whoever holds Grab at a cairn digs there, and two dig faster. What is dug stays dug.
        void Dig(in LegAsk a, int who, float dt)
        {
            int n = a.At; if (a.Hold != LegHold.Dig || (sea.More & LegMore.Cairns) == 0 || n >= LegState.CairnCount || sea.Cairns[n] >= LegState.Dug) return;
            dug[n] = Mathf.Min(1f, dug[n] + dt * DigPace[who] / DigSeconds); sea.Cairns[n] = dug[n] >= 1f ? LegState.Dug : (byte)Mathf.Min(LegState.Dug - 1, Mathf.FloorToInt(dug[n] * LegState.Dug));
        }

        // What is left in a thing goes where the thing goes. Aboard, it is part of the stores; off the raft it is kept here.
        const int CaskHolds = 8; const float RumWets = 0.1f; // a swig of rum: hardly a drink at all
        readonly HashSet<string> on = new HashSet<string>(); readonly Dictionary<string, int> kept = new Dictionary<string, int> { ["water"] = CaskHolds, ["hardtack"] = 6, ["limes"] = 4, ["rum"] = 4 };
        byte Helpings(string id) => (byte)Mathf.Clamp(!on.Contains(id) || id == "rum" ? kept[id] : id == "hardtack" ? Stores.Hardtack : id == "limes" ? Stores.Limes : Mathf.Min(CaskHolds, Mathf.FloorToInt(Stores.Drinks)), 0, 15);

        /// A real thing has gone onto the raft, or come off it again.
        public void Stow(string id)
        {
            if (!on.Add(id)) return;
            float drinks = Stores.Drinks; int n = kept.TryGetValue(id, out int k) ? k : 0; if ((id == "hardtack" || id == "limes") && n <= 0) return; // empty
            if (!Has(id)) Stores.Add(new Loot(id));
            if (id == "hardtack") Stores.Hardtack = n; else if (id == "limes") Stores.Limes = n; else if (id == "water") Stores.Drinks = Mathf.Min(LegDrinks, drinks + n);
        }
        public void Unstow(string id)
        {
            if (!on.Contains(id)) return;
            float drinks = Stores.Drinks; if (kept.ContainsKey(id)) kept[id] = Helpings(id);
            on.Remove(id); Stores.Drop(id); if (id == "water") Stores.Drinks = drinks - kept[id];
        }

        /// Whoever asks has it in their hands or a pocket; that has been seen to.
        bool UseHeld(int number, int who)
        {
            if (Bodies != null && ItemCatalog.Numbered(number)?.Id == "docbag") { if (Bodies.Hurts(who)) Bodies.Treat(who, BodyRules.Bandage); return false; }
            int fish = ItemCatalog.FishSlot(number); if (fish >= 0) return EatFish(fish, who); bool ate = UseFood(number, who, out bool mine); if (mine) return ate;
            var id = ItemCatalog.Numbered(number)?.Id; if (id == null || !kept.ContainsKey(id)) return false;
            Unstow(id); // taken up this very moment, before anyone counted
            bool food = id == "hardtack" || id == "limes"; if (kept[id] <= 0 || (food ? BodyOf(who).Food : BodyOf(who).Water) > 0.98f) return false; if (id == "rum") Bodies?.Treat(who, BodyRules.Rum);
            kept[id]--; Swallow(who, food ? 0.7f : 0f, food ? 0f : id == "rum" ? RumWets : 0.8f); return true;
        }

        /// Landed: this thing is that fish now, raw and whole.
        internal void Caught(int number, FishKind kind) { sea.SetFish(ItemCatalog.FishSlot(number), FishRules.Helpings(kind, false), false); sea.Fire.SetBlack(number, false); }
        /// Done on the fire. Half of it eaten raw leaves half of it to cook. False: it isn't a raw fish.
        internal bool Cook(int number)
        {
            int f = ItemCatalog.FishSlot(number); if (f < 0 || sea.Helpings(f) == 0 || sea.Cooked(f)) return false; var kind = KindIn(f);
            sea.SetFish(f, Mathf.CeilToInt(FishRules.Helpings(kind, true) * sea.Helpings(f) / (float)FishRules.Helpings(kind, false)), true); return true;
        }
        static FishKind KindIn(int slot) => slot < 3 ? FishKind.Silver : slot < 5 ? FishKind.Snapper : FishKind.Tunny;
        bool EatFish(int slot, int who)
        {
            int left = sea.Helpings(slot); if (left <= 0 || BodyOf(who).Food > 0.98f) return false; bool cooked = sea.Cooked(slot);
            sea.SetFish(slot, left - 1, cooked); Swallow(who, FishRules.Feeds(KindIn(slot), cooked), 0f); return true;
        }

        // ------------------------------------------------------------ time

        public void StepLeg(float dt, in LegAsk one, in LegAsk two)
        {
            for (; dt > 1e-6f; dt -= 1f / 60f) StepLegOnce(Mathf.Min(dt, 1f / 60f), one, two);
        }

        /// While one of the crew is ashore she lies where she is, whoever paddles and however little she carries.
        internal bool HoldFast;
        /// Each captain's own body, and what is seen of them this frame: LegBody writes Folk. Null while LegMore.Body is off: then the two share one, and nothing worse than a small sign comes of it.
        internal BodyMind Bodies { get; private set; } internal readonly BodyWorld[] Folk = { new BodyWorld { Hunger = 1f }, new BodyWorld { Hunger = 1f } };
        internal SeaBody BodyOf(int who) => Bodies != null ? Bodies.Self(who) : Body;
        /// How the crew are, for Tell. Whoever moves them writes it here.
        internal LegMate[] CrewAshore => sea.Crew; internal LegCrab[] CrabsNow => sea.Crabs;
        /// And the shark, for whoever minds it.
        internal ref SharkState SharkNow => ref sea.Shark; internal ref RaftWear WearNow => ref sea.Wear;
        /// How the raft holds. Null unless there is making: then she wears, and can be mended.
        internal RaftMind Timbers { get; private set; }
        /// The shark goes by what it finds there: a new board is as good as a sound log.
        internal RaftWear WearSeen { get { var w = sea.Wear; if (Timbers != null) for (int i = 0; i < RaftWear.Places; i++) if (Timbers.State.Board(i) != Patched.No) w[i] = WearStage.None; return w; } }
        /// And this is what it has left of it.
        internal void Gnawed(in RaftWear w)
        {
            if (Timbers == null) { sea.Wear = w; return; } Timbers.Wear = sea.Wear;
            for (int i = 0; i < RaftWear.Places; i++)
            {
                bool boarded = Timbers.State.Board(i) != Patched.No; var was = boarded ? WearStage.None : sea.Wear[i]; if (w[i] <= was || boarded && w[i] < WearStage.Cracked) continue;
                if (w[i] > sea.Wear[i]) Timbers.Wear[i] = w[i]; if (w[i] >= WearStage.Cracked) Timbers.Bitten(i);
            }
            sea.Wear = Timbers.Wear; sea.Raft = Timbers.State;
        }
        /// Mended, there. freed: the pillow was in it.
        internal bool MendRaft(MendWith with, HurtKind kind, int at, bool better, out bool freed)
        {
            freed = false; if (Timbers == null) return false; Timbers.Wear = sea.Wear; if (!Timbers.Mend(with, kind, at, better, out freed)) return false; sea.Raft = Timbers.State; return true;
        }
        /// For trying things out: what drifts there is no more.
        internal void Vanish(int piece) { if (sea.Pieces[piece].Bit == LegBit.Afloat) sea.Pieces[piece].Bit = LegBit.Gone; }
        internal void TellRaft() { if (Timbers != null) sea.Raft = Timbers.State; }
        /// A plank from the stores. False: there is none.
        internal bool TakePlank() { if (Stores.Boards < 1) return false; Stores.Boards--; return true; }
        /// The beach nearest to this place on the chart. Whoever leads knows where one can walk.
        internal System.Func<Vector2, Vector2> Beach;
        /// Goes up when the sea has had her. What lay on her is for whoever has the things themselves.
        internal int Lost { get; private set; } internal RaftRigs RigsLost;
        /// The raft is gone, with the stores and whatever stood on her. They come round on the nearest beach, hungry and thirsty.
        void Wrecked()
        {
            Timbers.Broken = false; Lost++; RigsLost = sea.Rigs; sea.Raft = Timbers.State; sea.Wear = default; sea.Rigs = default; sea.Frame = RaftFrame.Lost; shove = 0f; HoldFast = false;
            Stores.Food = 0; Stores.Boards = 0; Stores.Wood = 0; if (!Has("water")) Stores.Drinks = 0f; for (int i = 0; i < sea.PieceCount; i++) if (sea.Pieces[i].Bit == LegBit.Aboard) sea.Pieces[i].Bit = LegBit.Gone;
            Body.Food = Mathf.Min(Body.Food, WashedUp); Body.Water = Mathf.Min(Body.Water, WashedUp); PutLeg(Beach != null ? Beach(sea.At) : Shoreline(), sea.Heading); sea.Aground = true;
        }
        const float WashedUp = 0.3f;
        internal Vector2 Shoreline() { var out_ = (sea.At - leg.Island.At).normalized; float r = leg.Island.Radius + 6f; while (r > 5f) { var l = leg.Island.ToLocal(leg.Island.At + out_ * r); if (leg.Shape.Height(l.x, l.y) > 0.3f) break; r -= 0.5f; } return leg.Island.At + out_ * r; }

        // ---- building one

        /// One log laid down by somebody who stands here: the first of a raft, or beside those that lie there. shed: where a single log lay that is given up for this one.
        internal bool LayLog(Vector2 from, out Vector2? shed)
        {
            shed = null; if (Timbers == null || sea.Frame.Sort == RaftSort.Ship || !CanLay(leg, sea, from, out bool port, out var at, out float heading)) return false;
            if (at is Vector2 fresh) { if (sea.Frame.Any) shed = sea.At; sea.Frame = RaftFrame.First; Timbers.Afresh(); sea.Raft = Timbers.State; sea.Wear = default; PutLeg(fresh, heading); sea.Aground = true; return true; }
            if (!sea.Frame.Add(port, out float shift)) return false; Shift(shift); return true;
        }
        /// Everybody can work that out for themselves. at: a new place for the first log; none if it goes beside the others.
        internal static bool CanLay(LegPlan plan, in LegState s, Vector2 from, out bool port, out Vector2? at, out float heading)
        {
            port = false; at = null; heading = 0f; var f = s.Frame; if (f.Sort == RaftSort.Ship) return false;
            if (f.Sort == RaftSort.Logs)
            {
                var d = from - s.At; Vector2 bow = Chart2.Dir(s.Heading), side = new Vector2(bow.y, -bow.x); float x = Chart2.Dot(d, side), z = Chart2.Dot(d, bow); port = x < 0f;
                if (Mathf.Abs(x) < f.Logs * RaftNow.LogWide * 0.5f + 1.9f && Mathf.Abs(z) < 2.4f) return s.Aground && f.Logs < RaftFrame.Most; if (f.Logs > 1 || d.magnitude < 5f) return false;
            }
            // Where they stand, or a step or two from there: nobody has to look for the one right spot.
            for (int k = 0; k <= 8; k++) if (plan.BuildAt(k == 0 ? from : from + Chart2.Dir(k * 45f) * 1.6f, out var on, out heading) && Chart2.Dist(on, from) <= 3.2f) { at = on; return true; }
            return false;
        }
        /// A fresh log for the old one that is kept under that key: only on the sand, where she can be got at.
        internal bool Renew(int key) { if (Timbers == null || !sea.Aground) return false; Timbers.Wear = sea.Wear; if (!Timbers.Renew(key, sea.Frame)) return false; sea.Raft = Timbers.State; sea.Wear = Timbers.Wear; return true; }
        internal bool TieLog(int joint, int end) => sea.Aground && sea.Frame.Tie(joint, end);
        void Shift(float x) { var bow = Chart2.Dir(sea.Heading); sea.At += new Vector2(bow.y, -bow.x) * x; Nav.At = sea.At; }
        /// Logs that stayed behind when she went, and where. Whoever has the things themselves lays them there.
        internal int ShedLogs; internal Vector2 ShedAt;
        void Trim() { ShedAt = sea.At; sea.Frame.Trim(out int l, out int r, out float shift); ShedLogs += l + r; Shift(shift); }
        /// Water over the side.
        internal bool Bail(float much) { if (Timbers == null || Timbers.State.Water <= 0f) return false; Timbers.Bail(much); sea.Raft = Timbers.State; return true; }
        /// What lies on her and who is on her, for how deep she lies and how much she can bear.
        internal int Laden, People;
        /// What stands on her, and what has been made: LegMaking writes it here.
        internal ref RaftRigs RigsNow => ref sea.Rigs; internal ref uint MadeNow => ref sea.Made;
        internal void Meat(int meals) => Stores.Food += meals;

        void StepLegOnce(float dt, in LegAsk one, in LegAsk two)
        {
            RaftNow.Set(sea.Frame.Logs); Time += dt; Dig(one, 0, dt); Dig(two, 1, dt); Ripen(); StepFire(dt); if (sea.Rigs.Has(RigKind.Catcher)) Catch(dt);
            for (int i = 0; i < 2; i++) if (mouthful[i].In > 0f && mouthful[i].In - dt > 0f) mouthful[i].In -= dt; else Down(ref mouthful[i], i);
            if (Bodies != null) { Folk[0].Hunger = HungerOf(0); Folk[1].Hunger = HungerOf(1); Bodies.Step(dt, Two, Folk[0], Folk[1]); }
            else Body.Water = Mathf.Max(LegLowest, Body.Water - dt / LegWater); if (Bodies == null) Body.Food = Mathf.Max(LegLowest, Body.Food - dt * HungerOf(0) / LegFood);

            // The breeze sets towards the island and dies away under it. With nobody aboard she lies where she is.
            float off = Chart2.Dist(sea.At, leg.Island.At), out_ = leg.Island.Off(sea.At), inshore = Chart2.Smooth01((out_ - 6f) / 60f);
            var breeze = Chart2.Dir(leg.Way) * (0.12f * inshore);
            float astray = out_ - Fence; if (astray > 0f) breeze += (leg.Island.At - sea.At) * (astray * 0.03f / off); // far out it brings her round again
            if (sea.Rigs.Has(RigKind.Sail)) breeze += RaftRigs.Pull(sea.Heading, leg.Way) * inshore;
            if (leg.Other != null) breeze += Between(dt, one, two);
            if (!one.Aboard && !two.Aboard) { breeze = Vector2.zero; sea.Velocity *= Mathf.Exp(-1.2f * dt); }
            sea.Drift += (breeze - sea.Drift) * (1f - Mathf.Exp(-0.8f * dt));

            var was = sea; float bottom = -LegDraught(Ride), before = Touch(was.At, was.Heading);
            bool fast = HoldFast && sea.Aground || !sea.Frame.Floats; sea.Aground = fast; sea.Oar = Has("oar"); sea.Ride = Ride;
            LegMotion.Step(ref sea, one, two, dt);
            if (fast) shove = 0f; else if (shove > 0f) Shove(dt, was.At);
            float now = Touch(sea.At, sea.Heading);
            sea.Aground = fast || now > bottom; if (sea.Aground) touched = Time;
            if (sea.Aground && now > before + 1e-5f)
            {
                // The sand gives a little, more and more slowly, and then it doesn't.
                float into = (now - bottom) / SandGives;
                if (into < 1f) { float hold = Mathf.Exp(-14f * into * dt); sea.Velocity *= hold; sea.Turning *= hold; }
                else
                {
                    sea.At = was.At; sea.Velocity = Vector2.zero;
                    if (Touch(sea.At, sea.Heading) > Mathf.Max(before, bottom + SandGives) + 1e-5f) { sea.Heading = was.Heading; sea.Turning = 0f; }
                }
            }
            if (Timbers != null)
            {
                Timbers.Wear = sea.Wear; if (sea.Aground && !was.Aground && was.Velocity.sqrMagnitude > 0.4f) { int rock = leg.RockBy(sea.At, sea.Heading); if (rock >= 0) Timbers.Rock(rock, was.Velocity.magnitude); }
                Timbers.Logs = sea.Frame.Keys; if (sea.Frame.Any) Timbers.Step(dt, !sea.Aground, one.Aboard || two.Aboard, Ride, 0f, sea.Frame.Frail, sea.Frame.Over(Laden, People)); sea.Wear = Timbers.Wear; sea.Raft = Timbers.State;
                if (Timbers.Broken) Wrecked(); else if (was.Aground && !sea.Aground && sea.Frame.Loose) Trim();
            }
            Nav.At = sea.At; Nav.Velocity = sea.Velocity; Nav.Heading = sea.Heading; Nav.Turning = sea.Turning;
        }

        /// Rain in the cloth runs down into the barrel, until there is as much aboard as she can take.
        void Catch(float dt) => Stores.Drinks = Mathf.Max(Stores.Drinks, Mathf.Min(LegDrinks, Stores.Drinks + dt * Showers.At(sea.Seed, Time) / RaftRigs.DrinkEvery));

        /// A few metres off the beach already, and on the way in, whichever way she was heading: for trying things out, and for what is left of her.
        public void Nearly()
        {
            // Straight in from where they came, whichever way she points now.
            var on = Chart2.Dir(leg.Way); float all = Chart2.Dist(leg.From, leg.Island.At), far = Mathf.Max(1f, all - leg.Island.Radius - 6f); while (far < all && leg.Island.Off(leg.From + on * far) > 6f) far += 0.25f;
            while (far < all && leg.Under(leg.From + on * far, leg.Way) < -0.4f) far += 0.25f;
            PutLeg(leg.From + on * (far - 1f), leg.Way); sea.Velocity = Nav.Velocity = on * 2.4f;
        }
        /// Sets her down somewhere else, at rest.
        public void PutLeg(Vector2 at, float heading) { sea.At = Nav.At = at; sea.Heading = Nav.Heading = heading; sea.Velocity = sea.Drift = Vector2.zero; sea.Turning = 0f; sea.Aground = false; }

        /// How deep the underside goes: a hand's breadth, more when laden.
        public static float LegDraught(float ride) => 0.08f + 0.035f * Mathf.Min(ride, 3f);

        float Touch(Vector2 at, float heading) => leg.Under(at, heading);

        void Shove(float dt, Vector2 from)
        {
            shove -= dt;
            var out_ = (sea.Frame.Sort == RaftSort.Logs ? Chart2.Dir(sea.Heading) : (from - leg.Island.At).normalized) * ShoveSpeed;
            // Clear of the sand she only glides.
            if (Touch(from, sea.Heading) < -0.5f) { shove = 0f; return; }
            sea.Velocity += (out_ - sea.Velocity) * (1f - Mathf.Exp(-4f * dt)); sea.At = from + sea.Velocity * dt;
        }

        // ------------------------------------------------------------ asking for things

        /// Two asks for one thing: the first gets it, and the second is told no.
        public bool Do(in LegAsk ask, int who)
        {
            int n = ask.Which;
            switch (ask.Deed)
            {
                case LegDeed.Reach:
                    if (n >= sea.PieceCount || sea.Pieces[n].Bit != LegBit.Afloat || Chart2.Dist(leg.PieceAt(n, Time), sea.At) > 16f) return false;
                    sea.Pieces[n].Bit = LegBit.Aboard; sea.Pieces[n].By = (byte)who; PullIn(sea.Pieces[n].Kind);
                    return true;
                case LegDeed.Spot:
                    int fruit = n >> 4; n &= 15; if (n >= sea.SpotCount || sea.Spots[n] == 0) return false;
                    switch (leg.Shape.Spots[leg.Spots[n]].Kind)
                    {
                        // Asked for with a 1 above the spot: the cask in their arms is filled, and nobody drinks.
                        case SpotKind.Spring when fruit == 1: Unstow("water"); if (kept["water"] >= CaskHolds) return false; kept["water"] = CaskHolds; break;
                        case SpotKind.Spring: Swallow(who, 0f, 1f / SeaTuning.DrinkFills); // as much as they can hold
                            Stores.Drinks = Mathf.Max(Stores.Drinks, Has("water") ? LegDrinks : Has("barrel") || Has("pot") || CaskAboard ? 6f : 2f); break;
                        case SpotKind.Fruit:
                            // The one asked for. If the friend's hand was there first, the next one that hangs there.
                            if (fruit >= LegPlan.FruitOnBush || (sea.Spots[n] >> fruit & 1) == 0) for (fruit = 0; (sea.Spots[n] >> fruit & 1) == 0;) fruit++;
                            sea.Spots[n] &= (byte)~(1 << fruit); if (leg.Shape.Kind == IslandKind.Wild) picked.Add((n, fruit, Time)); Swallow(who, 0.21f / SeaTuning.MealFills, 0.06f / SeaTuning.DrinkFills); break;
                        case SpotKind.Curtain: sea.Spots[n]--; break;
                        default: sea.Spots[n]--; Stores.Wood += 2; break;
                    }
                    return true;
                case LegDeed.Eat:
                    if (BodyOf(who).Food > 0.98f || !Spend("food") && !Spend("limes")) return false;
                    Swallow(who, 0.7f, 0f); return true;
                case LegDeed.Drink:
                    if (BodyOf(who).Water > 0.98f || !Spend("drink")) return false;
                    Swallow(who, 0f, 0.8f); return true;
                case LegDeed.UseHeld: return UseHeld(n, who);
                case LegDeed.PushOff:
                    if (!sea.Frame.Floats) return false;
                    if (!sea.Aground && Time - touched > 0.5f) return false; // she may be just lifting off and settling again
                    shove = sea.Frame.Sort == RaftSort.Logs ? ShoveSeconds * 2.4f : ShoveSeconds; return true; // she lies higher up
                default: return false;
            }
        }

        /// It does them good once it is down, not when the hand goes out.
        void Swallow(int who, float food, float water) { ref var m = ref mouthful[who & 1]; Down(ref m, who & 1); m = new Mouthful { In = SwallowSeconds, Food = food, Water = water }; }
        void Down(ref Mouthful m, int who) { if (m.In <= 0f) return; m.In = 0f; if (Bodies != null) { Bodies.Fed(who, m.Food, m.Water); return; } if (m.Food > 0f) Body.Eat(m.Food); if (m.Water > 0f) Body.Drink(m.Water); }
        struct Mouthful { public float In, Food, Water; }
        readonly Mouthful[] mouthful = new Mouthful[2]; const float SwallowSeconds = 1.08f;

        /// On the bigger island what is picked grows again, about a day after.
        void Ripen() { while (picked.Count > 0 && Time - picked[0].At > SeaTuning.DayLength) { sea.Spots[picked[0].Spot] |= (byte)(1 << picked[0].Fruit); picked.RemoveAt(0); } }
        readonly List<(int Spot, int Fruit, float At)> picked = new List<(int, int, float)>();

        bool CaskAboard => sea.Pieces[0].Bit == LegBit.Aboard;

        void PullIn(byte kind)
        {
            if (kind == LegPlan.Cask) Stores.Drinks = Mathf.Min(LegDrinks, Stores.Drinks + 4f);
            else if (kind == LegPlan.Crate) Stores.Food += 2;
            else if (kind == LegPlan.Plank) Stores.Boards++;
            else Stow(ItemCatalog.All[kind - LegPlan.FirstItem].Id); // the real thing comes aboard with it
        }
    }
}
