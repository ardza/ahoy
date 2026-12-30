using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>Where the crabs of an island live, and where their heap is. The same on every PC. Metres in the island's own space.</summary>
    public sealed class CrabPlaces
    {
        /// The heap's own size: how thick it is to walk round, and how far from its middle things are laid down.
        public const float Thick = 0.8f, Round = 1.45f;
        public Vector2 Heap; public readonly List<Vector2> Homes = new List<Vector2>();

        /// Null on an island without sand enough for them.
        public static CrabPlaces Of(IslandShape s)
        {
            var all = new List<Vector2>(); foreach (var p in s.Spots) if (p.Kind == SpotKind.Crabbing) all.Add(new Vector2(p.At.x, p.At.z));
            if (all.Count < 2) return null;
            // The heap is at the one nearest to where they land: whoever sees a crab run off with something can still catch up with it.
            int best = 0; for (int i = 1; i < all.Count; i++) if (Chart2.Dist(all[i], s.Landing) < Chart2.Dist(all[best], s.Landing)) best = i;
            var c = new CrabPlaces { Heap = all[best] }; all.RemoveAt(best); c.Homes.AddRange(all); return c;
        }

        /// Where the things on the heap lie, in turn: at its foot, on the side towards the landing.
        public Vector2 Slot(int k, Vector2 landing) => Heap + Chart2.Dir(Chart2.Heading(landing - Heap) + (k % 3 - 1) * 55f) * Round;
    }

    /// Something on the raft that they'd have.
    public struct CrabLoot { public int Number; public Vector2 At; }
    public struct CrabCaptain { public bool Here, Aboard; public Vector2 At; public float Speed; }
    public enum CrabDid : byte { Took, Dropped, Brought }
    public struct CrabNews { public CrabDid Did; public int Crab, Number, Slot; public Vector2 At; }

    /// <summary>
    /// What the three crabs do, for whoever leads. Mostly they potter about on the sand, and run from anybody who comes near; quick hands can
    /// catch one. Once the captains have been away from the raft for a good while, the crabs come for what is on it, one thing each, and carry
    /// it to their heap. Chased off, they drop it. Nothing they take is ever out of reach, and they hurt nobody.
    /// </summary>
    public sealed class LegCrabs
    {
        public const float Rising = 1.2f, Sinking = 1.5f, Reach = 1.9f;
        const float Potter = 0.7f, Dash = 4.6f, Coming = 2.1f, Carrying = 1.5f, Hurried = 2.1f, Grabbing = 0.8f, Dashes = 1.1f, Breath = 0.4f;
        /// How long they have to be away before the first time, and after that. / How far away counts. / The most that lies on the heap.
        const float First = 100f, Again = 170f, Away = 14f; public const int Most = 3;
        /// Until another one comes in the place of one that was caught: longer every time.
        const float Another = 150f;

        enum Doing { Under, Rising, Pottering, Running, Coming, Grabbing, Carrying }
        sealed class Crab
        {
            public ShoreWalker Feet; public Doing Doing; public float Left, Run, Sit, Facing; public bool Raids, Dashing; public int Number, Wants = -1, Has = -1, Home; public Vector2 Goal, Up;
        }

        readonly ShoreGround ground; readonly CrabPlaces places; readonly Vector2 landing; readonly Crab[] crabs = new Crab[LegState.CrabCount]; uint dice; float away; int raids, caught; Vector2 raftWas;
        public readonly CrabCaptain[] Captains = new CrabCaptain[2]; public readonly List<CrabLoot> Loot = new List<CrabLoot>(); public readonly List<CrabNews> News = new List<CrabNews>();
        /// Which places at the heap are taken: whoever leads says so.
        public readonly bool[] Full = new bool[Most];
        /// They are after the raft now.
        public bool Raiding { get { foreach (var c in crabs) if (c.Raids) return true; return false; } }
        public int Raids => raids;

        public LegCrabs(uint seed, ShoreGround g, CrabPlaces p, Vector2 land)
        {
            ground = g; places = p; landing = land; dice = Hash.Mix(seed, 0xC4AB5u);
            for (int i = 0; i < crabs.Length; i++) { var c = crabs[i] = new Crab { Number = i, Feet = new ShoreWalker(g), Home = i % p.Homes.Count }; c.Feet.Put(p.Homes[c.Home], 0f); c.Left = 2f + 3f * i; }
        }

        float Next() => Hash.Unit(dice = Hash.Mix(dice, 0x9E37u));

        // ------------------------------------------------------------ every step

        public void Step(bool aground, float dt)
        {
            Time(aground, dt);
            for (int i = 0; i < crabs.Length; i++) One(i, crabs[i], aground, dt);
        }

        void Time(bool aground, float dt)
        {
            bool alone = aground; foreach (var c in Captains) if (c.Here && (c.Aboard || ground.RaftGap(c.At) < Away)) alone = false;
            if (alone && !Raiding) away += dt; if (!aground) { away = Mathf.Min(away, First * 0.5f); return; }
            if (away < (raids == 0 ? First : Again) || Raiding || Loot.Count == 0) return;
            int room = 0; foreach (bool f in Full) if (!f) room++; int go = Mathf.Min(room, Loot.Count);
            if (go == 0) return; float wait = 1f; bool any = false; if (!Landfall(out var from)) { away = 0f; return; }
            foreach (var c in crabs) { if (go == 0) break; if (c.Doing != Doing.Under && c.Doing != Doing.Pottering || c.Doing == Doing.Under && c.Left > 30f) continue; if (!Spot(from, 3f, out var at)) continue; if (c.Doing == Doing.Pottering) Sink(c, 0f); c.Raids = any = true; c.Left = Sinking + wait; wait += 2.4f; c.Up = at; go--; }
            away = 0f; if (any) raids++;
        }

        /// A stretch of dry sand some way from the raft, for them to come out of.
        bool Landfall(out Vector2 at)
        {
            var raft = ground.OnRaft(0f, 0f); float start = Next() * 360f; at = default;
            for (int pass = 0; pass < 3; pass++) for (int k = 0; k < 24; k++)
                {
                    at = raft + Chart2.Dir(start + k * 137.5f) * (9f - 1.5f * pass); if (Dry(at) && ground.Stand(at) && !Seen(at, 6f)) return true;
                }
            return false;
        }
        bool Spot(Vector2 by, float within, out Vector2 at)
        {
            for (int k = 0; k < 16; k++) { at = by + Chart2.Dir(Next() * 360f) * (within * Mathf.Sqrt(Next())); if (Dry(at) && ground.Stand(at) && Apart(at)) return true; }
            at = by; return ground.Stand(by);
        }
        bool Dry(Vector2 p) => ground.Height(p) > 0.15f && ground.Height(p) < 1.9f;
        bool Apart(Vector2 at) { foreach (var c in crabs) if (c.Doing != Doing.Under && Chart2.Dist(c.Feet.At, at) < 1.2f || c.Doing == Doing.Under && c.Raids && Chart2.Dist(c.Up, at) < 1.2f) return false; return true; }
        bool Seen(Vector2 at, float within) { foreach (var c in Captains) if (c.Here && Chart2.Dist(c.At, at) < within) return true; return false; }
        float Nearest(Vector2 at, out Vector2 who) { float best = 1e9f; who = default; foreach (var c in Captains) if (c.Here && !c.Aboard && Chart2.Dist(c.At, at) < best) { best = Chart2.Dist(c.At, at); who = c.At; } return best; }

        void One(int i, Crab c, bool aground, float dt)
        {
            float near = Nearest(c.Feet.At, out var who);
            switch (c.Doing)
            {
                case Doing.Under:
                    if ((c.Left -= dt) > 0f) return;
                    if (c.Raids && !aground) { c.Raids = false; c.Left = 4f; return; }
                    if (!c.Raids) { if (!Spot(places.Homes[c.Home], 5f, out c.Up) || Seen(c.Up, 7f)) { c.Left = 3f; return; } }
                    c.Feet.Put(c.Up, 0f); c.Facing = Next() * 360f; c.Doing = Doing.Rising; c.Left = Rising; return;
                case Doing.Rising:
                    if ((c.Left -= dt) > 0f) return; c.Doing = c.Raids ? Doing.Coming : Doing.Pottering; c.Sit = 0.5f; c.Goal = c.Feet.At; c.Wants = -1; return;
                case Doing.Pottering:
                    if (Startled(near)) { Bolt(c); return; }
                    if (c.Sit > 0f) { c.Sit -= dt; if (c.Sit <= 0f && !Spot(places.Homes[c.Home], 5f, out c.Goal)) c.Goal = c.Feet.At; return; }
                    if (Walk(c, c.Goal, Potter, dt)) c.Sit = 1.5f + 4f * Next(); return;
                case Doing.Running: Run(c, near, who, dt); return;
                case Doing.Coming: Come(c, aground, dt); return;
                case Doing.Grabbing:
                    if (!aground) { Home(c); return; }
                    float was = c.Left; c.Left -= dt; if (was > 0.35f && c.Left <= 0.35f) { if (!Lies(c.Wants)) { c.Doing = Doing.Coming; c.Wants = -1; return; } c.Has = c.Wants; News.Add(new CrabNews { Did = CrabDid.Took, Crab = i, Number = c.Has, At = c.Feet.At }); }
                    if (c.Left <= 0f) c.Doing = Doing.Carrying; return;
                case Doing.Carrying:
                    if (c.Has < 0) { Home(c); return; }
                    if (Walk(c, places.Heap, near < 4f ? Hurried : Carrying, dt) || Chart2.Dist(c.Feet.At, places.Heap) < CrabPlaces.Round + 0.5f)
                    {
                        int slot = -1; for (int k = 0; k < Full.Length && slot < 0; k++) if (!Full[k]) slot = k; bool there = Chart2.Dist(c.Feet.At, places.Heap) < 3.5f && slot >= 0;
                        if (there) Full[slot] = true; News.Add(new CrabNews { Did = there ? CrabDid.Brought : CrabDid.Dropped, Crab = i, Number = c.Has, Slot = slot, At = there ? places.Slot(slot, landing) : c.Feet.At }); c.Has = -1; Home(c); return;
                    }
                    if (c.Feet.Lost) Home(c); return;
            }
        }

        /// Whoever runs is noticed from further off.
        bool Startled(float near) { float fast = 0f; foreach (var c in Captains) if (c.Here) fast = Mathf.Max(fast, c.Speed); return near < 2.2f + 0.5f * Mathf.Min(fast, 6f); }

        void Bolt(Crab c) { c.Doing = Doing.Running; c.Run = c.Left = 0f; c.Dashing = false; c.Raids = false; c.Wants = -1; c.Feet.Forget(); }

        /// In short dashes, never quite straight, with a breath in between. When it has had enough, or nobody follows, it digs itself in.
        void Run(Crab c, float near, Vector2 who, float dt)
        {
            c.Run += dt; c.Left -= dt;
            if (c.Dashing) { if (Walk(c, c.Goal, Dash, dt) || c.Left <= 0f) { c.Dashing = false; c.Left = Breath; c.Feet.Forget(); } return; }
            // It rears up and looks at them, claws and all.
            if (near < 8f) Turn(c, Chart2.Heading(who - c.Feet.At), dt); if (c.Left > 0f) return;
            if (c.Run > 1.5f && near > 5f || c.Run > 9f && near > 1.2f) { Home(c); return; }
            if (near > 7f) return; float from = near < 100f && near > 0.01f ? Chart2.Heading(c.Feet.At - who) : c.Facing, side = Next() < 0.5f ? 1f : -1f;
            for (int far = 0; far < 2; far++) for (int k = 0; k < 7; k++)
                {
                    float turn = (25f + 22f * k) * (k % 2 == 0 ? side : -side); var to = c.Feet.At + Chart2.Dir(from + turn) * (Dash * Dashes * (far == 0 ? 0.9f : 0.45f));
                    if (!ground.Stand(to) || ground.Height(to) < 0f || !ground.Straight(c.Feet.At, to)) continue; c.Goal = to; c.Dashing = true; c.Left = Dashes; return;
                }
            c.Left = Breath; // cornered
        }

        /// What it wants while it hasn't seen yet what there is.
        const int OnTheWay = -2;
        void Come(Crab c, bool aground, float dt)
        {
            if (!aground) { Home(c); return; }
            // To the side of her that is nearest to it, and there it takes what is nearest: never round to the far side, where the water is.
            if (c.Wants != OnTheWay) { c.Wants = OnTheWay; var edge = ground.RaftSide(c.Feet.At); var off = c.Feet.At - edge; c.Goal = edge + off * (0.75f / Mathf.Max(0.1f, off.magnitude)); }
            if (!Walk(c, c.Goal, Coming, dt) && ground.RaftGap(c.Feet.At) > 0.85f) { if (c.Feet.Lost) Home(c); return; }
            if (ground.RaftGap(c.Feet.At) > 1.6f) { Home(c); return; } // no way there
            c.Wants = Choose(c); if (c.Wants < 0) { Home(c); return; }
            c.Feet.Forget(); c.Facing = Chart2.Heading(ground.RaftSide(c.Feet.At) - c.Feet.At); c.Doing = Doing.Grabbing; c.Left = Grabbing;
        }

        /// The nearest that none of the others is after.
        int Choose(Crab c)
        {
            int best = -1; float near = 1e9f;
            foreach (var l in Loot) { bool other = false; foreach (var o in crabs) other |= o != c && (o.Wants == l.Number || o.Has == l.Number); float d = Chart2.Dist(l.At, c.Feet.At); if (!other && d < near) { near = d; best = l.Number; } }
            return best;
        }
        bool Lies(int number) { foreach (var l in Loot) if (l.Number == number && number >= 0) return true; return false; }

        /// Down into the sand, and up again where it lives. It takes nothing with it.
        void Home(Crab c) => Sink(c, 6f + 6f * Next());
        void Sink(Crab c, float more) { Drop(c.Number); c.Doing = Doing.Under; c.Left = Sinking + more; c.Raids = false; c.Wants = -1; c.Feet.Forget(); }

        /// Sideways, whichever side is the nearer. True when there.
        bool Walk(Crab c, Vector2 to, float speed, float dt)
        {
            bool there = c.Feet.Walk(to, 0.15f, speed, dt); if (c.Feet.Speed < 0.05f) return there;
            float a = c.Feet.Heading - 90f, b = c.Feet.Heading + 90f; Turn(c, Mathf.Abs(Chart2.Turn(c.Facing, a)) <= Mathf.Abs(Chart2.Turn(c.Facing, b)) ? a : b, dt); return there;
        }
        static void Turn(Crab c, float to, float dt) { float t = Chart2.Turn(c.Facing, to), most = 420f * dt; c.Facing += Mathf.Clamp(t, -most, most); }

        // ------------------------------------------------------------ what captains do to them

        /// There to be caught or chased off, by somebody who stands here. A friend sees it a little late, so it isn't measured closely.
        public bool Within(int i, Vector2 from) { if (i < 0 || i >= crabs.Length) return false; var c = crabs[i]; return c.Doing != Doing.Under && c.Doing != Doing.Rising && Chart2.Dist(c.Feet.At, from) < Reach + 1.5f; }

        void Drop(int i) { var c = crabs[i]; if (c.Has < 0) return; News.Add(new CrabNews { Did = CrabDid.Dropped, Crab = i, Number = c.Has, At = c.Feet.At }); c.Has = -1; }
        /// It drops what it has, and is off.
        public void Boot(int i) { Drop(i); Bolt(crabs[i]); }
        /// Somebody has it. Another takes its place after a while.
        public void Caught(int i) { Drop(i); Sink(crabs[i], Another * (1 + caught++)); }
        /// What it was to have isn't there after all.
        public void Missed(int i) { crabs[i].Has = -1; Home(crabs[i]); }

        // ------------------------------------------------------------ told

        public void Tell(LegCrab[] into, Find island)
        {
            for (int i = 0; i < crabs.Length; i++)
            {
                var c = crabs[i]; into[i] = new LegCrab
                {
                    Phase = c.Doing == Doing.Under ? LegCrabPhase.Buried : c.Doing == Doing.Rising ? LegCrabPhase.Stirring : c.Has >= 0 ? LegCrabPhase.Carrying : c.Doing == Doing.Running ? LegCrabPhase.Fleeing : LegCrabPhase.Coming,
                    Carries = (byte)(c.Has + 1), At = island.ToChart(c.Feet.At), Heading = Mathf.Repeat(c.Facing + island.Facing, 360f),
                };
            }
        }
    }
}
