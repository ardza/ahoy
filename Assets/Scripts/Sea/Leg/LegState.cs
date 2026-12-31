using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    // The first leg: what one PC needs to know to show it, and what a captain can ask for. No objects, no words, only numbers.

    public enum LegBit : byte { Afloat, Aboard, /* it was aboard, and went down with the raft */ Gone }

    /// Something bobbing nearby. Where it is comes from the seed and the time (LegPlan.PieceAt), so it isn't here.
    public struct LegPiece
    {
        /// LegPlan.Cask, Crate or Plank; from LegPlan.FirstItem on, that plus the thing's place in ItemCatalog.All.
        public byte Kind;
        public LegBit Bit;
        /// Who has it aboard: 0 the host or a lone captain, 1 the guest. Nothing while afloat.
        public byte By;
    }

    /// Which of the later parts of the island are switched on. The guest goes by the host's.
    [System.Flags] public enum LegMore : ushort { None, WashedUp = 1, Cairns = 2, Store = 4, Fire = 8, Crabs = 16, Crew = 32, Shark = 64, Making = 128,
        /* left out of Making, for playing without: the map one draws, and the raft's wear */ NoMap = 256, NoWear = 512,
        /* a body for each captain: hunger and thirst that matter, falls, lying there and being got up */ Body = 1024 }

    public enum LegCrabPhase : byte { Buried, Stirring, Coming, Carrying, Fleeing }

    /// One of the three that come for the cargo.
    public struct LegCrab
    {
        public LegCrabPhase Phase;
        /// What it has: 0 nothing, otherwise the thing's number plus one. The same numbers as ItemObject.Number.
        public byte Carries;
        /// On the chart, and which way it faces in degrees.
        public Vector2 At; public float Heading;
    }

    /// What one of the crew is about ashore. Goes on the wire: new ones at the end.
    public enum AshorePhase : byte { Seated, Hopping, Standing, Mending, Going, Carrying, Boarding, Swimming, GivingUp }

    /// One of the crew as everybody sees them. On the chart, like the raft.
    public struct LegMate
    {
        public AshorePhase Phase;
        /// Whose load they have the other end of, or are coming to take: 0 nobody's, 1 the host's or a lone captain's, 2 the guest's. 3: called back aboard.
        public byte With;
        public Vector2 At;
        /// Degrees on the chart, and metres a second over the ground.
        public float Heading, Speed;
        /// What they carry in their arms, in the order they got it: how many, and each thing's number plus one.
        public const int MostArms = 3;
        public byte Arms, Arm0, Arm1, Arm2;
        public int Arm(int i) => i >= Arms ? -1 : (i == 0 ? Arm0 : i == 1 ? Arm1 : Arm2) - 1;
        internal void Load(int number) { byte n = (byte)(number + 1); if (Arms == 0) Arm0 = n; else if (Arms == 1) Arm1 = n; else Arm2 = n; Arms++; }
    }

    /// <summary>Everything that is true at sea in the first leg. Make one with New; copy it with CopyFrom, which makes no garbage.</summary>
    public struct LegState
    {
        public const int MostPieces = 8, MostSpots = 16, CrabCount = 3, CairnCount = 12, CrewCount = 3;
        /// A cairn dug right down.
        public const byte Dug = 100;

        public uint Seed;
        /// Seconds since she set sail.
        public float Time;

        // ---- the raft. Metres and degrees on the chart; LegPlan.World turns them into places in the world.
        public Vector2 At, Velocity;
        /// 0 is +Z, 90 is +X. Any number of turns.
        public float Heading, Turning;
        /// How the water and the breeze carry her here, m/s.
        public Vector2 Drift;
        public bool Aground;
        /// Laden: 0 bare, 1 about ten load, seldom over 3. And whether there is an oar to paddle with.
        public float Ride; public bool Oar;
        /// Where each captain is in the stroke, 0..1, and how far into it their weight is, 0..1.
        public float Stroke0, Stroke1, Effort0, Effort1;

        // ---- stores and needs, shared by everyone aboard
        /// 1 full .. 0 empty. SeaBody.Stage says when it matters.
        public float Food, Water;
        public byte Drinks, Meals, Planks, Wood;
        /// What is left in the water cask, the hardtack tin, the net of limes and the rum jug, wherever they are. Never over 15.
        public byte Cask, Tin, Net, Jug;
        public int Left(string id) => id == "water" ? Cask : id == "hardtack" ? Tin : id == "limes" ? Net : id == "rum" ? Jug : 0;
        /// The fish that are about, four bits for each place for one (ItemCatalog.FishSlot): helpings left, and 8 if it is cooked.
        public uint Catch;
        public int Helpings(int slot) => (int)(Catch >> slot * 4 & 7);
        public bool Cooked(int slot) => (Catch >> slot * 4 & 8) != 0;
        internal void SetFish(int slot, int helpings, bool cooked) => Catch = Catch & ~(15u << slot * 4) | (uint)(Mathf.Clamp(helpings, 0, 7) | (cooked ? 8 : 0)) << slot * 4;
        /// The same for a thing with this number, a fish or not.
        public int Left(int number, string id) { int f = ItemCatalog.FishSlot(number); if (f < 0 && (More & LegMore.Fire) != 0 && Fire.Left(number) is int k && k >= 0) return k; return f >= 0 ? Helpings(f) : Left(id); }

        // ---- what is about. Only the first PieceCount and SpotCount mean anything.
        public byte PieceCount, SpotCount;
        public LegPiece[] Pieces;
        /// What each of the island's spots still has, in the order of LegPlan.Spots. 255: always. A fruit bush: a bit for each fruit that hangs there.
        public byte[] Spots;


        // ---- more to do ashore. What is washed up, and the driftwood, are ordinary things: they aren't here.
        public LegMore More;
        /// How far each cairn is dug, 0 .. Dug. Stays as it was left. Which one is right comes from the seed.
        public byte[] Cairns;
        /// Who leans on the rope of the store: 0 nobody, 1 the host, 2 the guest, 3 a thing set on its end. Then RopeThing is that thing's number plus one.
        public byte RopeBy, RopeThing;
        /// How far the hatch stands open, 0 .. 1.
        public float Hatch;
        /// Pieces of driftwood in the ring of stones, and whether it burns.
        public byte FireWood; public bool FireLit;
        /// And everything else about it. Means nothing unless More has Fire.
        public FireState Fire;
        public LegCrab[] Crabs;
        /// Pip, Oda and Doc ashore. Whoever sits in their seat, or isn't here, is Seated.
        public LegMate[] Crew;
        /// The shark. Its marks are told even while it is away.
        public SharkState Shark;
        /// Where it has bitten the raft. Stays with her, from one leg to the next.
        public RaftWear Wear;

        /// What stands on the raft that was made by hand. / Everything made since she set sail, a bit for each of Crafts.All: what the book learns from.
        public RaftRigs Rigs; public uint Made;

        /// How the raft is holding. Means nothing unless More has Making: what wears can be mended. Goes on the wire by itself (RaftWire), not with the rest.
        public RaftState Raft;
        /// How the captains are. Means nothing unless More has Body. On the wire by itself as well (BodyWire). There, Food and Water are the host's; every PC goes by its own captain's.
        public BodiesNow Bodies;
        public bool Wears => (More & (LegMore.Making | LegMore.NoWear)) == LegMore.Making;
        /// What she is made of: the ship's raft until the sea has had it. With At and Heading in the same message.
        public RaftFrame Frame;

        public static LegState New() => new LegState { Crew = new LegMate[CrewCount], Crabs = new LegCrab[CrabCount], Cairns = new byte[CairnCount], Pieces = new LegPiece[MostPieces], Spots = new byte[MostSpots], Food = 1f, Water = 1f, Bodies = BodiesNow.New };

        public void CopyFrom(in LegState s)
        {
            var p = Pieces ?? new LegPiece[MostPieces]; var b = Spots ?? new byte[MostSpots]; var c = Crabs ?? new LegCrab[CrabCount]; var d = Cairns ?? new byte[CairnCount]; var e = Crew ?? new LegMate[CrewCount];
            System.Array.Copy(s.Pieces, p, MostPieces); System.Array.Copy(s.Spots, b, MostSpots); System.Array.Copy(s.Crabs, c, CrabCount); System.Array.Copy(s.Cairns, d, CairnCount); System.Array.Copy(s.Crew, e, CrewCount);
            this = s; Pieces = p; Spots = b; Crabs = c; Cairns = d; Crew = e;
        }
    }

    /// Something asked for once. Which: the piece for Reach, the spot for Spot (and which fruit, from the fifth bit up), the thing's number for Stack (driftwood on the fire)
    /// and Weigh (on the end of the rope), the crab for Boot.
    public enum LegDeed : byte { None, Reach, Spot, Eat, Drink, PushOff, Stack, Light, Boot, Weigh, /* a mouthful of the thing with this number, in the hands or a pocket of whoever asks */ UseHeld, /* a blow at the shark that landed, SharkRules.Blow */ Strike, /* it has me: which go that was */ Bitten, /* a fishing pole of the branch with this number and the hooks, both carried by whoever asks */ MakePole,
        /* the thing with this number, into the arms of one of the crew ashore */ Hand, /* and out of them again */ TakeBack,
        /* hold these together: the place in Crafts.All */ Make, /* what is rigged up on the raft is two things again: a RigKind */ TakeDown,
        /* charcoal, bark, or the map out of the other's hands: LegChart */ Chart, /* about their own body: BodyRules.Say */ Body }

    /// Something kept up ashore for as long as Grab is held. At: which cairn, for Dig. Heave is pushing the hatch open from inside.
    public enum LegHold : byte { None, Dig, Rope, Heave, /* at the dead shark */ Haul, /* at the friend who lies there: with both hands, or on the face */ Wake, WakeWet }

    /// <summary>What one captain is doing and asking for this frame.</summary>
    public struct LegAsk
    {
        // ---- held: true for as long as it goes on
        /// On the raft. While nobody is, she waits where she is.
        public bool Aboard;
        public bool Paddling;
        /// Which edge they kneel at, seen from aft: -1 port, 1 starboard.
        public sbyte Side;
        /// 1 forward .. -1 back, and 1 bow to the right .. -1 to the left.
        public float Push, Turn;
        public LegHold Hold; public byte At;
        // ---- once
        public LegDeed Deed; public byte Which;

        public LegAsk Held { get { var a = this; a.Deed = LegDeed.None; a.Which = 0; return a; } }
    }

    /// <summary>
    /// How paddling moves her in open water. The one truth uses it, and so can a PC that wants to see its own stroke at once.
    /// A stroke is a long smooth pull and a short rest; two captains add up, and on opposite sides they cancel each other's pull to the side.
    /// </summary>
    public static class LegMotion
    {
        /// Seconds from one stroke to the next, and the share of it spent pulling.
        public const float StrokeSeconds = 1.15f, Pulling = 0.62f;
        const float Hands = 0.50f, WithOar = 0.69f;                // m/s2 at the height of an even pull, spread over the stroke: an oar goes a fifth faster than a hand, two rowers 45% faster than one
        const float Rough = 0.235f, Smooth = 0.07f, SideDrag = 5f; // what the water takes
        const float Swing = 50f, Veer = 6f, SwingDrag = 1.5f;     // degrees
        const float Finest = 1f / 60f;

        public static void Step(ref LegState s, in LegAsk one, in LegAsk two, float dt)
        {
            float pull = s.Wears ? s.Raft.Pull(s.Wear) * s.Frame.Pull : 1f, full = s.Wears ? s.Raft.Heavy : 1f;
            while (dt > 1e-6f) { float h = Mathf.Min(dt, Finest); Fine(ref s, one, two, h, pull, full); dt -= h; }
        }

        /// The push of a stroke at this point in it. Averages 1 over a whole stroke.
        public static float Pull(float phase) { if (phase >= Pulling) return 0f; float w = Mathf.Sin(Mathf.PI * phase / Pulling); return w * w * (2f / Pulling); }

        static void Fine(ref LegState s, in LegAsk a, in LegAsk b, float dt, float worn, float full)
        {
            s.Time += dt;
            float heavy = (0.9f + 0.1f * Mathf.Min(s.Ride, 3f)) * full, push = 0f, push2 = 0f, turn = 0f, veer = 0f;
            Stroke(ref s.Stroke0, ref s.Effort0, a, s.Oar, dt, ref push, ref turn, ref veer);
            Stroke(ref s.Stroke1, ref s.Effort1, b, s.Oar, dt, ref push2, ref turn, ref veer);
            push = (push + push2) * worn; turn *= worn;
            if (s.Aground) { s.Velocity = Vector2.zero; s.Turning = 0f; return; }

            Vector2 bow = Chart2.Dir(s.Heading), side = new Vector2(bow.y, -bow.x), through = s.Velocity - s.Drift;
            float u = Chart2.Dot(through, bow), v = Chart2.Dot(through, side);
            u += (push - (Rough * u * Mathf.Abs(u) + Smooth * u)) * (dt / heavy);
            v -= (Rough * v * Mathf.Abs(v) + Smooth * v) * SideDrag * (dt / heavy);
            s.Velocity = s.Drift + bow * u + side * v;
            s.Turning += ((turn * Swing + veer * Veer) / heavy - SwingDrag * s.Turning) * dt;
            s.At += s.Velocity * dt;
            s.Heading += s.Turning * dt;
        }

        static void Stroke(ref float phase, ref float effort, in LegAsk a, bool oar, float dt, ref float push, ref float turn, ref float veer)
        {
            float want = Mathf.Clamp01(Mathf.Max(Mathf.Abs(a.Push), Mathf.Abs(a.Turn)));
            bool on = a.Paddling && want > 0.05f;
            // A stroke once begun is finished, gently; a new one starts from the beginning.
            effort = Mathf.MoveTowards(effort, on ? want : 0f, dt * (on ? 6f : 3f));
            if (!on && effort <= 0f) { phase = 0f; return; }
            phase += dt / StrokeSeconds; if (phase >= 1f) phase -= 1f;
            float pull = Pull(phase) * effort * (oar ? WithOar : Hands), ahead = Mathf.Clamp(a.Push, -1f, 1f), about = Mathf.Clamp(a.Turn, -1f, 1f);
            // Pulling on the left takes her bow to the right easily. The other way is a sweep: it works, but it costs some of the push.
            float with = -a.Side * about;
            push += pull * ahead * (ahead < 0f ? 0.7f : 1f) * (1f - 0.25f * Mathf.Abs(about));
            turn += Pull(phase) * effort * about * (a.Side == 0 ? 0.8f : with >= 0f ? 1f : 0.72f) * (oar ? 1.1f : 0.95f);
            // Left alone it only wags her nose a little, stroke by stroke. Two on opposite sides don't even do that.
            veer -= a.Side * ahead * (Pull(phase) - 1f) * effort;
        }

        /// <summary>
        /// Turns the way a captain wants to go, seen in the world, into forward, back and turn. She gathers way from the first stroke, while
        /// she is still swinging round. Straight back backs her, unless round says to turn and face it.
        /// turning: how fast she swings now, so that it is eased off in time. side: the edge knelt at, which has an easy way round.
        /// </summary>
        public static void Aim(Vector2 way, float heading, out float push, out float turn, float turning = 0f, bool round = false, int side = 0)
        {
            float size = Mathf.Min(1f, way.magnitude); push = turn = 0f;
            if (size < 0.1f) return;
            float off = Chart2.Turn(heading, Chart2.Heading(way)), far = Mathf.Abs(off);
            if (round || far <= 125f)
            {
                // Right behind, either way round will do: the one she is swinging already, or the easy one. Never first one and then the other.
                if (far > 140f) { float now = Mathf.Abs(turning) > 4f ? Mathf.Sign(turning) : far > 165f && side != 0 ? -side : Mathf.Sign(off); if (now != Mathf.Sign(off)) off = now * (360f - far); }
                push = size * Mathf.Lerp(1f, 0.8f, Mathf.InverseLerp(30f, 100f, far)); turn = size * Mathf.Clamp((off - turning * 0.4f) / 26f, -1f, 1f);
            }
            else { push = -size * Mathf.InverseLerp(125f, 150f, far); turn = size * Mathf.Clamp((-Mathf.Sign(off) * (180f - far) - turning * 0.4f) / 34f, -1f, 1f); }
        }
    }

    /// <summary>What the seed lays out for the first leg: one island in plain sight and a few things on the way. The same on every PC.</summary>
    public sealed class LegPlan
    {
        public const byte Cask = 0, Crate = 1, Plank = 2, FirstItem = 16;
        /// Without an oar or a rope; with an oar; with a rope. From the captain's hands to the thing.
        public const float ArmReach = 2.3f, OarReach = 4.2f, RopeReach = 7.5f;

        public readonly uint Seed; public readonly SeaChart Chart; public readonly Find Island; public readonly IslandShape Shape;
        /// Which of the island's spots can be used in this leg, as places in Shape.Spots.
        public readonly int[] Spots;
        readonly Vector2[] home = new Vector2[LegState.MostPieces]; readonly float[] sway = new float[LegState.MostPieces];
        public const int PieceCount = 3;

        // ---- sailing on
        /// Two bits above the seed proper: the sea goes on past the first island, and they have reached the second. So whoever is told the seed knows all of it.
        public const uint GoesOn = 1u << 30, Further = 1u << 31, Proper = GoesOn - 1u;
        /// The land that isn't walked on now: the second island seen from the first, and the first once they are at the second. Null where the sea ends at the first.
        public readonly Find Other; public readonly bool AtSecond;
        /// Which way the breeze sets them, and the point it is reckoned from. / What floats about: more where there is a crossing.
        public readonly float Way; public readonly Vector2 From; public readonly int Afloat;
        /// Off the shoulder of the first island, where the crossing begins in earnest. Means something only where the sea goes on.
        public readonly Vector2 Corner;
        /// How near the second's edge they are when it takes over, and how near whoever may not go there is let: too soon, not all aboard, or back again.
        public const float Arrives = 95f, NotYet = 115f, NotBack = 45f;

        public LegPlan(uint seed) : this(seed, new SeaChart(seed & Proper, true)) { }
        /// The same sea, with the second island in place of the first.
        public LegPlan Onward() => new LegPlan(Seed | GoesOn | Further, Chart);

        LegPlan(uint seed, SeaChart chart)
        {
            Seed = seed; seed &= Proper; Chart = chart; var first = Chart.FirstDay[0]; Island = first; Way = Chart.FirstHeading; Afloat = PieceCount;
            if ((Seed & (GoesOn | Further)) != 0)
            {
                // Off to one side of the beach they land on, so that nobody has to row all the way round to get there. A stack of rock with a path up it: nothing like the first.
                var d = new Rng(Hash.Mix(seed, 0x2EC0u)); var land = Chart.Shape(first).Landing; float side = d.Sign, wide = first.Radius + 6f, way = first.Facing + side * d.Range(82f, 94f), far = first.Radius + d.Range(187f, 198f);
                var from = first.ToChart(land); Corner = first.ToChart(new Vector2(side * wide * 0.96f, -wide * 0.34f)); var at = first.At + Chart2.Dir(way) * far;
                var second = new Find { Id = -101, Kind = FindKind.SmallIsland, Island = IslandKind.Lookout, At = at, Facing = Chart2.Heading(at - Corner) + d.Range(-14f, 14f), Seed = d.Next() };
                Afloat = PieceCount + 2; AtSecond = (Seed & Further) != 0; Other = AtSecond ? first : second; if (AtSecond) { Island = second; From = from; Way = Chart2.Heading(at - from); }
                var on2 = (at - Corner).normalized; var over = new Vector2(on2.y, -on2.x); float left = d.Sign, open = Chart2.Dist(at, Corner) - second.Radius;
                for (int i = 0; i < 2; i++) { home[PieceCount + i] = Corner + on2 * (open * (i == 0 ? d.Range(0.22f, 0.3f) : d.Range(0.66f, 0.74f))) + over * ((i == 0 ? left : -left) * d.Range(8f, 12f)); sway[PieceCount + i] = d.Range(0f, 6.28f); }
            }
            Shape = Chart.Shape(Island);
            var spots = new List<int>();
            for (int i = 0; i < Shape.Spots.Count && spots.Count < LegState.MostSpots; i++) if (UsesOf(Shape.Spots[i].Kind) > 0) spots.Add(i);
            Spots = spots.ToArray();
            var r = new Rng(Hash.Mix(seed, 0x1E6u)); Vector2 on = Chart2.Dir(Chart.FirstHeading), across = new Vector2(on.y, -on.x);
            float s = r.Sign, gap = Chart.LegDistance - (first.Island == IslandKind.Wild ? 64f + IslandShape.WiderBy : first.Radius);
            // Few, and each by itself: one in sight from the start, two along the way, and none of them in it.
            Lay(0, r.Range(14f, 17f), s * r.Range(5f, 7f)); Lay(1, gap * r.Range(0.35f, 0.4f), -s * r.Range(6f, 9f)); Lay(2, gap * r.Range(0.66f, 0.71f), s * r.Range(6f, 9f));
            void Lay(int i, float ahead, float aside) { home[i] = on * ahead + across * aside; sway[i] = r.Range(0f, 6.28f); }
        }

        LegCairns cairns;
        /// "One up, one down". Not worked out until somebody asks it to Work or Finish.
        public LegCairns Cairns => cairns ??= new LegCairns(this);

        /// What is at each place, for a voyage that left these behind.
        public byte KindOf(int i, int leftBehind) => i == 0 ? Cask : i == 2 || i == 4 ? Crate : i == 3 ? Plank : leftBehind >= 0 ? (byte)(FirstItem + leftBehind) : Plank;

        /// Riding the swell in one spot. They don't drift off: the raft is what moves.
        public Vector2 PieceAt(int i, float time) { float t = time * 0.35f + sway[i]; return home[i] + new Vector2(Mathf.Sin(t) * 0.35f, Mathf.Sin(t * 1.31f) * 0.3f); }
        public float PieceYaw(int i, float time) => sway[i] * 57.3f + 14f * Mathf.Sin(time * 0.3f + sway[i]);

        /// A bit for each fruit on a bush. 255 is a spring, which is never empty.
        public const int FruitOnBush = 5;
        /// Strokes of the cutlass until growth across the way is down.
        public const byte CutStrokes = 3;
        public static byte UsesOf(SpotKind k) => k == SpotKind.Spring ? (byte)255 : k == SpotKind.Fruit ? (byte)((1 << FruitOnBush) - 1) : k == SpotKind.Wood ? (byte)1 : k == SpotKind.Curtain ? CutStrokes : (byte)0;

        /// <summary>
        /// The chart lies well away from the ship, which stays put at the middle of the world: nothing out here can be mistaken for being
        /// on her decks or inside her hull. Beyond the island is further off still.
        /// </summary>
        public Vector3 Origin { get { var d = Chart2.Dir(Chart.FirstHeading) * 1200f; return new Vector3(d.x, 0f, d.y); } }
        public Vector3 World(Vector2 p, float y = 0f) { var o = Origin; return new Vector3(o.x + p.x, y, o.z + p.y); }
        public Vector2 OnChart(Vector3 world) { var o = Origin; return new Vector2(world.x - o.x, world.z - o.z); }

        /// The highest ground anywhere under the raft; far down where there's no land near.
        public float Under(Vector2 at, float heading)
        {
            if (Island.Off(at) > 0f) return -40f;
            Vector2 bow = Chart2.Dir(heading), side = new Vector2(bow.y, -bow.x); float high = -40f;
            for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++)
                {
                    var l = Island.ToLocal(at + side * (x * RaftNow.Deck.x * 0.5f) + bow * (z * RaftNow.Deck.y * 0.5f));
                    high = Mathf.Max(high, Shape.Height(l.x, l.y));
                }
            // A rock in the shallows stops her as a bank of sand would: she never comes to lie over one.
            Rocks();
            var mid = Island.ToLocal(at); var fore = Island.ToLocal(at + bow) - mid; var over = Island.ToLocal(at + side) - mid;
            for (int i = 0; i < rocks.Length; i++)
            {
                var r = rocks[i]; float dx = r.x - mid.x, dz = r.z - mid.y; if (dx * dx + dz * dz > 25f) continue;
                float x = Mathf.Max(0f, Mathf.Abs(dx * over.x + dz * over.y) - RaftNow.Deck.x * 0.5f), z = Mathf.Max(0f, Mathf.Abs(dx * fore.x + dz * fore.y) - RaftNow.Deck.y * 0.5f);
                float off = Mathf.Sqrt(x * x + z * z) - r.w; if (off < RockBank) high = Mathf.Max(high, Mathf.Lerp(0.6f, Mathf.Min(-0.6f, r.y), off / RockBank));
            }
            return high;
        }
        Vector4[] rocks; const float RockBank = 0.7f;
        void Rocks() { if (rocks != null) return; var l = new List<Vector4>(); foreach (var p in Shape.Props) { float t = LegShore.Thick(p); if (t > 0f && p.At.y < 1f) l.Add(new Vector4(p.At.x, p.At.y, p.At.z, t)); } rocks = l.ToArray(); }

        /// The place on her edge (as in RaftWear) that a rock lies against, or -1: then what stopped her is sand.
        public int RockBy(Vector2 at, float heading)
        {
            if (Island.Off(at) > 0f) return -1; Rocks(); Vector2 bow = Chart2.Dir(heading), side = new Vector2(bow.y, -bow.x); var mid = Island.ToLocal(at); var fore = Island.ToLocal(at + bow) - mid; var over = Island.ToLocal(at + side) - mid;
            float best = RockBank * 0.72f; Vector2 hit = default; bool any = false;
            foreach (var r in rocks)
            {
                float dx = r.x - mid.x, dz = r.z - mid.y; if (dx * dx + dz * dz > 25f) continue; var p = new Vector2(dx * over.x + dz * over.y, dx * fore.x + dz * fore.y);
                var on = new Vector2(Mathf.Clamp(p.x, -RaftNow.Deck.x * 0.5f, RaftNow.Deck.x * 0.5f), Mathf.Clamp(p.y, -RaftNow.Deck.y * 0.5f, RaftNow.Deck.y * 0.5f)); float off = (p - on).magnitude - r.w; if (off < best) { best = off; hit = on; any = true; }
            }
            if (!any) return -1; int place = 0; float near = float.MaxValue; for (int i = 0; i < RaftWear.Places; i++) { float d = (RaftState.LogAt(i) - hit).sqrMagnitude; if (d < near) { near = d; place = i; } } return place;
        }

        /// Where logs can lie side by side for a raft, near this place on the chart: at the water's edge, on even sand, with a clear way out to deep water. heading: out to sea.
        public bool BuildAt(Vector2 near, out Vector2 at, out float heading)
        {
            at = near; heading = 0f; if (Island.Off(near) > 0f) return false; var l = Island.ToLocal(near); float H(Vector2 p) => Shape.Height(p.x, p.y);
            const float Wide = 1.5f; var down = new Vector2(H(l - new Vector2(Wide, 0f)) - H(l + new Vector2(Wide, 0f)), H(l - new Vector2(0f, Wide)) - H(l + new Vector2(0f, Wide))); float steep = down.magnitude / (2f * Wide);
            if (steep < 0.02f || steep > 0.36f) return false; down /= down.magnitude; float best = 0.14f; Vector2 on = default; bool any = false;
            for (float t = -3f; t <= 3.5f; t += 0.25f) { var p = l + down * t; float off = Mathf.Abs(H(p) - 0.10f); if (off < best) { best = off; on = p; any = true; } }
            if (!any) return false; var side = new Vector2(down.y, -down.x); Rocks();
            for (float t = 0f; ; t += 0.5f)
            {
                var p = on + down * t; if (t > 24f) return false; float r = t < 2f ? 1.1f : 1.7f;
                foreach (var k in rocks) { float dx = k.x - p.x, dz = k.z - p.y; if (dx * dx + dz * dz < (r + k.w) * (r + k.w)) return false; }
                if (t < 1f) foreach (var o in Shape.Props) { float k = LegShore.Thick(o); if (k > 0f && Chart2.Dist(new Vector2(o.At.x, o.At.z), p) < k + 1.1f) return false; }
                float h = Mathf.Max(H(p + side * 0.8f), H(p - side * 0.8f)); if (h > 0.45f) return false; if (h < -0.9f) break;
            }
            at = Island.ToChart(on); heading = Chart2.Heading(Island.ToChart(on + down) - at); return true;
        }

        /// How far it is to the nearest land's edge.
        public float Off(Vector2 at) => Other == null ? Island.Off(at) : Mathf.Min(Island.Off(at), Other.Off(at));
        /// On or right by the island they have left, or haven't got to yet.
        public bool OnOther(Vector2 at) => Other != null && Other.Off(at) < 0f;

        /// In the island's own space to the chart.
        public Vector2 ToChart(Vector3 local) => Island.ToChart(new Vector2(local.x, local.z));
    }

    /// <summary>
    /// The first leg as it is lived on one PC. Alone or as host: Lead, then each frame Do for whatever has been asked and Step.
    /// As guest: Follow, then Show for each word from the host. Everyone reads State and Plan.
    /// </summary>
    public sealed class Leg
    {
        /// Null on the guest's PC: only the host has a voyage.
        public Voyage Voyage { get; private set; }
        public LegPlan Plan { get; private set; }
        public bool Leads => Voyage != null;
        /// Whoever leads, when there is more to do ashore: where one can walk, and what lies about from the ship. Otherwise null.
        public LegShore Shore { get; private set; }
        public ref LegState State => ref state;
        LegState state = LegState.New();

        /// haul and left: item ids, as for Voyage. wear: what the raft has brought along from the last leg.
        public static Leg Lead(uint seed, IEnumerable<string> haul, IEnumerable<string> left, IEnumerable<string> crew, LegMore more = LegMore.None, RaftWear wear = default)
        {
            var g = new Leg { Plan = new LegPlan(seed) };
            g.Voyage = Voyage.ForLeg(g.Plan, haul, left, crew, more);
            if (more != LegMore.None) g.Shore = new LegShore(g.Plan, (more & LegMore.WashedUp) != 0 ? g.Voyage.StillLeft : null);
            g.Voyage.WearNow = wear; g.Voyage.Tell(ref g.state);
            return g;
        }

        public static Leg Follow(in LegState first)
        {
            var g = new Leg { Plan = new LegPlan(first.Seed) }; g.state.CopyFrom(first); return g;
        }

        /// Guest: how things are now.
        public void Show(in LegState s) { if (s.Seed != Plan.Seed && s.Seed == (Plan.Seed | LegPlan.Further) && Plan.Other != null) Plan = Plan.Onward(); if (s.Seed == Plan.Seed) state.CopyFrom(s); }

        /// Whoever leads: something asked for once. who: 0 host, 1 guest. False if it can't be had, or the other was first.
        public bool Do(in LegAsk ask, int who)
        {
            if (Voyage == null || ask.Deed == LegDeed.None) return false;
            bool done = Voyage.Do(ask, who); Voyage.Tell(ref state); return done;
        }

        /// The second island takes the place of the first. Plan changes, and everything ashore begins anew; what they have and how they are comes along.
        void SailOn()
        {
            Plan = Plan.Onward(); Voyage.Onward(Plan); if (state.More != LegMore.None) Shore = new LegShore(Plan, (state.More & LegMore.WashedUp) != 0 ? Voyage.OnTheSecond : null);
        }

        /// Whoever leads: time passes. two is default when there is no friend.
        public void Step(float dt, in LegAsk one, in LegAsk two)
        {
            if (Voyage == null || dt <= 0f) return;
            Voyage.StepLeg(dt, one, two); if (Voyage.Arrived) SailOn(); Voyage.Tell(ref state);
        }
    }
}
