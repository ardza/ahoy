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
        const float SandGives = 0.07f, ShoveSeconds = 1.8f, ShoveSpeed = 1.5f, Fence = 430f;

        LegPlan leg; LegState sea; float shove; int leftBehind = -1;

        public static Voyage ForLeg(LegPlan plan, IEnumerable<string> haul, IEnumerable<string> left, IEnumerable<string> crew, LegMore more = LegMore.None)
        {
            var v = new Voyage(plan.Chart) { leg = plan, sea = LegState.New() };
            foreach (var i in haul) v.Stores.Add(new Loot(i));
            if (crew != null) v.CrewAboard.AddRange(crew);
            // One thing they ran past in the minute. It floats, or it wouldn't be here. The Bell never comes back by itself.
            var out_ = new List<string>(); foreach (var i in left) if (i != "bell" && !Leavings.IsSinker(i) && ItemCatalog.Get(i) != null) out_.Add(i);
            out_.Sort(System.StringComparer.Ordinal);
            if (out_.Count > 0) v.leftBehind = ItemCatalog.All.FindIndex(d => d.Id == out_[(int)(Hash.Mix(plan.Seed, 0x1EFu) % (uint)out_.Count)]);

            foreach (var i in left) { int n = ItemCatalog.All.FindIndex(d => d.Id == i); if (n >= 0 && n != v.leftBehind && i != "bell" && !v.StillLeft.Contains(n)) v.StillLeft.Add(n); }
            v.sea.More = more;
            if ((more & LegMore.Cairns) != 0) foreach (var i in Treasure) { int n = ItemCatalog.All.FindIndex(d => d.Id == i); if (v.StillLeft.Remove(n)) { v.InChest = n; break; } }

            v.sea.Seed = plan.Seed; v.sea.Heading = v.Nav.Heading = plan.Chart.FirstHeading;
            v.sea.PieceCount = LegPlan.PieceCount; v.sea.SpotCount = (byte)plan.Spots.Length;
            for (int i = 0; i < LegPlan.PieceCount; i++) v.sea.Pieces[i].Kind = plan.KindOf(i, v.leftBehind);
            for (int i = 0; i < plan.Spots.Length; i++) v.sea.Spots[i] = LegPlan.UsesOf(plan.Shape.Spots[plan.Spots[i]].Kind);
            return v;
        }

        /// How things are, for showing and for the other PC.
        public void Tell(ref LegState s)
        {
            sea.Time = Time; sea.Ride = Ride; sea.Oar = Has("oar"); sea.Food = Body.Food; sea.Water = Body.Water;
            sea.Drinks = Few(Stores.Drinks); sea.Meals = Few(Stores.Meals + Stores.Limes); sea.Planks = Few(Stores.Boards); sea.Wood = Few(Stores.Wood);
            s.CopyFrom(sea);
        }
        static byte Few(float n) => (byte)Mathf.Clamp(Mathf.FloorToInt(n), 0, 255);

        /// Numbers of what went down with the ship and hasn't turned up afloat. Not the Bell.
        internal readonly List<int> StillLeft = new List<int>();

        /// The thing in the chest, or -1. Of what was left behind, the first of these: worth the digging, and small enough to go in.
        public int InChest { get; private set; } = -1;
        static readonly string[] Treasure = { "hammer", "docbag", "spyglass", "lantern", "tar", "rum", "limes", "candlestick", "pot", "concertina", "hardtack", "spoon" };
        public const float DigSeconds = 4.5f; const int ChestFood = 3;
        readonly float[] dug = new float[LegState.CairnCount];

        /// Whoever holds Grab at a cairn digs there, and two dig faster. What is dug stays dug.
        void Dig(in LegAsk a, float dt)
        {
            int n = a.At; if (a.Hold != LegHold.Dig || (sea.More & LegMore.Cairns) == 0 || n >= LegState.CairnCount || sea.Cairns[n] >= LegState.Dug) return;
            dug[n] = Mathf.Min(1f, dug[n] + dt / DigSeconds); sea.Cairns[n] = dug[n] >= 1f ? LegState.Dug : (byte)Mathf.Min(LegState.Dug - 1, Mathf.FloorToInt(dug[n] * LegState.Dug));
            if (sea.Cairns[n] >= LegState.Dug && n == leg.Cairns.Finish().Right) Stores.Food += ChestFood;
        }

        /// Ashore: a real thing has gone onto the raft, or come off it again.
        public void Stow(string id) { if (!Has(id)) Stores.Add(new Loot(id)); }
        public void Unstow(string id) => Stores.Drop(id);

        // ------------------------------------------------------------ time

        public void StepLeg(float dt, in LegAsk one, in LegAsk two)
        {
            for (; dt > 1e-6f; dt -= 1f / 60f) StepLegOnce(Mathf.Min(dt, 1f / 60f), one, two);
        }

        void StepLegOnce(float dt, in LegAsk one, in LegAsk two)
        {
            Time += dt; Dig(one, dt); Dig(two, dt);
            Body.Water = Mathf.Max(LegLowest, Body.Water - dt / LegWater); Body.Food = Mathf.Max(LegLowest, Body.Food - dt / LegFood);

            // The breeze sets towards the island and dies away under it. With nobody aboard she lies where she is.
            float off = Chart2.Dist(sea.At, leg.Island.At), inshore = Chart2.Smooth01((off - 70f) / 60f);
            var breeze = Chart2.Dir(Chart.FirstHeading) * (0.12f * inshore);
            if (off > Fence) breeze += (leg.Island.At - sea.At) * ((off - Fence) * 0.03f / off); // far out it brings her round again
            if (!one.Aboard && !two.Aboard) { breeze = Vector2.zero; sea.Velocity *= Mathf.Exp(-1.2f * dt); }
            sea.Drift += (breeze - sea.Drift) * (1f - Mathf.Exp(-0.8f * dt));

            var was = sea; float bottom = -LegDraught(Ride), before = Touch(was.At, was.Heading);
            sea.Aground = false; sea.Oar = Has("oar"); sea.Ride = Ride;
            LegMotion.Step(ref sea, one, two, dt);
            if (shove > 0f) Shove(dt, was.At);
            float now = Touch(sea.At, sea.Heading);
            sea.Aground = now > bottom;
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
            Nav.At = sea.At; Nav.Velocity = sea.Velocity; Nav.Heading = sea.Heading; Nav.Turning = sea.Turning;
        }

        /// Sets her down somewhere else, at rest.
        public void PutLeg(Vector2 at, float heading) { sea.At = Nav.At = at; sea.Heading = Nav.Heading = heading; sea.Velocity = sea.Drift = Vector2.zero; sea.Turning = 0f; sea.Aground = false; }

        /// How deep the underside goes: a hand's breadth, more when laden.
        public static float LegDraught(float ride) => 0.08f + 0.035f * Mathf.Min(ride, 3f);

        float Touch(Vector2 at, float heading) => leg.Under(at, heading);

        void Shove(float dt, Vector2 from)
        {
            shove -= dt;
            var out_ = (from - leg.Island.At).normalized * ShoveSpeed;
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
                    if (n >= sea.SpotCount || sea.Spots[n] == 0) return false;
                    if (sea.Spots[n] != 255) sea.Spots[n]--;
                    switch (leg.Shape.Spots[leg.Spots[n]].Kind)
                    {
                        case SpotKind.Spring: Body.Water = 1f; Stores.Drinks = Mathf.Max(Stores.Drinks, Has("water") ? LegDrinks : Has("barrel") || Has("pot") || CaskAboard ? 6f : 2f); break;
                        case SpotKind.Fruit: Body.Food = Mathf.Min(1f, Body.Food + 0.35f); Body.Water = Mathf.Min(1f, Body.Water + 0.1f); Stores.Food++; break;
                        default: Stores.Wood += 2; break;
                    }
                    return true;
                case LegDeed.Eat:
                    if (Body.Food > 0.98f || !Spend("food") && !Spend("limes")) return false;
                    Body.Eat(0.7f); return true;
                case LegDeed.Drink:
                    if (Body.Water > 0.98f || !Spend("drink")) return false;
                    Body.Drink(0.8f); return true;
                case LegDeed.PushOff:
                    if (!sea.Aground) return false;
                    shove = ShoveSeconds; return true;
                default: return false;
            }
        }

        bool CaskAboard => sea.Pieces[0].Bit == LegBit.Aboard;

        void PullIn(byte kind)
        {
            if (kind == LegPlan.Cask) Stores.Drinks = Mathf.Min(LegDrinks, Stores.Drinks + 4f);
            else if (kind == LegPlan.Crate) Stores.Food += 2;
            else if (kind == LegPlan.Plank) Stores.Boards++;
            else Stores.Add(new Loot(ItemCatalog.All[kind - LegPlan.FirstItem].Id));
        }
    }
}
