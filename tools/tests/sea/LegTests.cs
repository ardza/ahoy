using System;
using System.Collections.Generic;
using UnityEngine;
using Ahoy.AtSea;

/// The first leg, by pretend captains: from many seeds the island is reached in good time, everything on the way can be had, she can always be got off again.
static class LegTests
{
    static int checks, wrong; static readonly Dictionary<string, int> seen = new Dictionary<string, int>();
    static void Is(bool ok, string what) { checks++; if (ok) return; wrong++; seen.TryGetValue(what, out int n); seen[what] = n + 1; if (n < 3) Console.WriteLine("  WRONG " + what); }
    static readonly string[] None = new string[0];

    /// Paddles towards a place on the chart. side: the edge knelt at.
    static LegAsk Towards(in LegState s, Vector2 to, int side, float strength = 1f) { LegMotion.Aim((to - s.At).normalized * strength, s.Heading, out float p, out float t); return new LegAsk { Aboard = true, Paddling = true, Side = (sbyte)side, Push = p, Turn = t }; }

    static float Go(Leg g, Func<Vector2> to, float near, float most, int captains, float dt, Func<bool> done = null)
    {
        float t = 0;
        while (t < most)
        {
            if (done != null ? done() : Chart2.Dist(g.State.At, to()) < near) return t;
            var a = Towards(g.State, to(), -1); var b = captains > 1 ? Towards(g.State, to(), 1) : default;
            g.Step(dt, a, b); t += dt;
        }
        return -1;
    }

    static float Median(List<float> l) { l.Sort(); return l[l.Count / 2]; }

    public static bool Run(int seeds, int from = 0)
    {
        checks = wrong = 0; var one = new List<float>(); var two = new List<float>(); var all = new List<float>(); var off = new List<float>(); float beat = 1f / 60f;
        for (int k = from; k < from + seeds; k++)
        {
            uint seed = (uint)k * 7919u + 11u; string at = "seed " + seed;
            // Straight there, bare hands, nothing saved; then two captains; then with a full load.
            for (int c = 1; c <= 2; c++)
            {
                var g = Leg.Lead(seed, None, None, None); float t = Go(g, () => g.Plan.Island.At, 0, 600, c, beat, () => g.State.Aground);
                Is(t > 0, "island not reached"); if (t > 0) (c == 1 ? one : two).Add(t);
                if (c == 1) Is(t > 105 && t < 240, "one captain, straight there: not about two to four minutes");
                if (c == 1 && k < from + 6)
                {
                    // Not one frame's length may matter.
                    foreach (float dt in new[] { 1f / 30f, 1f / 144f }) { var h = Leg.Lead(seed, None, None, None); float u = Go(h, () => h.Plan.Island.At, 0, 600, 1, dt, () => h.State.Aground); Is(MathF.Abs(u - t) < 2.5f, "the frame rate changes how long it takes"); }
                }
            }
            // Everything on the way, then ashore, every spot, and off again.
            {
                var haul = k % 2 == 0 ? new[] { "oar", "water", "keg", "bell", "sailcloth", "barrel", "hardtack" } : new[] { "spoon" };
                var g = Leg.Lead(seed, haul, new[] { "rope", "portrait", "bell", "saw", "pillow" }, new[] { "pip" }); float t = 0; float reach = LegPlan.ArmReach + 1f;
                Is(g.State.Pieces[1].Kind >= LegPlan.FirstItem, "nothing left behind is met"); var id = Ahoy.ItemCatalog.All[g.State.Pieces[1].Kind - LegPlan.FirstItem]; Is(id.Id != "bell" && !id.Sinks, "the wrong thing floats by");
                {
                    // Not a sea full of things: one near the start, and nothing in the way of whoever just goes for the island.
                    int near = 0; var on = Chart2.Dir(g.Plan.Chart.FirstHeading); for (int i = 0; i < g.State.PieceCount; i++) { var q = g.Plan.PieceAt(i, 0f); if (q.magnitude < 50f) near++; Is(MathF.Abs(q.x * on.y - q.y * on.x) > 4f, "a piece right in the way"); for (int j = 0; j < i; j++) Is(Chart2.Dist(q, g.Plan.PieceAt(j, 0f)) > 35f, "two pieces together"); }
                    Is(g.State.PieceCount == 3 && near == 1, "too many things in the water");
                }
                for (int i = 0; i < g.State.PieceCount; i++)
                {
                    int n = i; float u = Go(g, () => g.Plan.PieceAt(n, g.State.Time), reach, 300, 1, beat); Is(u >= 0, "piece not reached"); t += MathF.Max(0, u);
                    var ask = new LegAsk { Aboard = true, Deed = LegDeed.Reach, Which = (byte)i };
                    Is(g.Do(ask, 0), "piece can't be had"); Is(!g.Do(ask, 1), "both got the same piece"); Is(g.State.Pieces[i].Bit == LegBit.Aboard && g.State.Pieces[i].By == 0, "piece not aboard");
                }
                float w = Go(g, () => g.Plan.Island.At, 0, 600, 1, beat, () => g.State.Aground); Is(w >= 0, "island not reached laden"); all.Add(t + w);
                Is(g.State.Drinks >= 4 && g.State.Meals >= 2, "stores don't add up"); Is(t + w < 330, "gathering everything takes too long");
                Is(g.State.Water < 0.75f && g.State.Food > 0.3f, "needs at the wrong pace");
                Is(g.Do(new LegAsk { Deed = LegDeed.Drink }, 0) && g.Do(new LegAsk { Deed = LegDeed.Eat }, 0), "can't eat and drink");
                // Nobody aboard for a long while: she stays.
                var where = g.State.At; for (int i = 0; i < 600; i++) g.Step(0.5f, default, default); Is(Chart2.Dist(where, g.State.At) < 0.6f, "she wandered off the beach"); Is(g.State.Water > 0.1f && g.State.Food > 0.1f && !g.Voyage.Over, "someone died");
                for (int i = 0; i < g.State.SpotCount; i++)
                {
                    var kind = g.Plan.Shape.Spots[g.Plan.Spots[i]].Kind; int left = g.State.Spots[i]; Is(left > 0, "a spot that can't be used"); bool Use(int which, int who) => g.Do(new LegAsk { Deed = LegDeed.Spot, Which = (byte)(i | which << 4) }, who);
                    if (kind != SpotKind.Fruit) { for (int j = 0; j < Math.Min(left, 4); j++) Is(Use(0, j & 1), "spot can't be used"); g.Step(0.6f, default, default); g.Step(0.6f, default, default); if (left != 255) Is(!Use(0, 0), "spot never runs out"); else { g.Voyage.Body.Water = 0.1f; Is(Use(0, 0), "the spring is dry"); g.Step(0.6f, default, default); g.Step(0.6f, default, default); Is(g.State.Water > 0.98f, "one drink at the spring doesn't fill them"); g.Voyage.Body.Food = 0.3f; g.Step(0.02f, default, default); } continue; }
                    // The fruit asked for goes, and only that one. Both hands on one: the second gets another, and never the same.
                    Is(left == (1 << LegPlan.FruitOnBush) - 1, "bush isn't full"); float food = g.State.Food; Is(Use(3, 0) && g.State.Spots[i] == (left & ~8), "another fruit than the one asked for"); Is(g.State.Food <= food, "fed before the bite");
                    g.Step(0.6f, default, default); g.Step(0.6f, default, default); Is(food > 0.78f || MathF.Abs(g.State.Food - food - 0.21f) < 0.02f, "a fruit doesn't feed as it should");
                    Is(Use(1, 0) && Use(1, 1) && System.Numerics.BitOperations.PopCount(g.State.Spots[i]) == LegPlan.FruitOnBush - 3, "two hands on one fruit"); Is(Use(15, 0) && Use(4, 1) && g.State.Spots[i] == 0, "bush not bare after five"); Is(!Use(2, 0), "a sixth fruit");
                    g.Step(0.6f, default, default); g.Step(0.6f, default, default); Is(g.State.Spots[i] == 0, "it grew back");
                }
                // On the bigger island they grow again in about a day, each in its place, and on the present one never.
                if (k < from + 2) { for (float t2 = 0; t2 < SeaTuning.DayLength + 5f; t2 += 5f) g.Step(5f, default, default); for (int i = 0; i < g.State.SpotCount; i++) if (g.Plan.Shape.Spots[g.Plan.Spots[i]].Kind == SpotKind.Fruit) Is(g.State.Spots[i] == (g.Plan.Shape.Kind == IslandKind.Wild ? 31 : 0), "fruit grows when it shouldn't, or doesn't when it should"); g.Voyage.Body.Food = g.Voyage.Body.Water = 1f; g.Step(0.02f, default, default); }
                var late = Leg.Follow(g.State); late.Show(g.State); for (int i = 0; i < g.State.SpotCount; i++) Is(late.State.Spots[i] == g.State.Spots[i], "a late guest sees other fruit");
                Is(g.State.Water > 0.97f && g.State.Food > 0.9f && g.State.Wood > 0, $"the island does no good: water {g.State.Water:0.00} food {g.State.Food:0.00} wood {g.State.Wood}");
                // A guest shown the state has the same picture.
                var f = Leg.Follow(g.State); f.Show(g.State); bool same = Chart2.Dist(f.Plan.Island.At, g.Plan.Island.At) == 0 && f.Plan.Spots.Length == g.Plan.Spots.Length; for (int i = 0; i < g.State.PieceCount; i++) same &= f.State.Pieces[i].Kind == g.State.Pieces[i].Kind && Chart2.Dist(f.Plan.PieceAt(i, 77), g.Plan.PieceAt(i, 77)) == 0; Is(same && !f.Leads, "the guest sees another world");
            }
            // From every side: run aground, and off again, both by pushing off and by paddling.
            for (int a = 0; a < 360; a += k < from + 40 ? 30 : 90)
            {
                var g = Leg.Lead(seed, a % 60 == 0 ? new[] { "bell", "keg", "water", "barrel", "sailcloth", "oar", "portrait", "harpoon" } : None, None, null); var isle = g.Plan.Island.At; var from_ = isle + Chart2.Dir(a) * (g.Plan.Shape.LandRadius + 14f);
                g.Voyage.PutLeg(from_, a * 1.7f); float t = Go(g, () => isle, 0, 120, 1 + a / 30 % 2, beat, () => g.State.Aground); Is(t >= 0, "can't land from here");
                for (int i = 0; i < 240; i++) g.Step(beat, Towards(g.State, isle, 1), default); // hard on
                float shoreAt = Chart2.Dist(g.State.At, isle); Is(shoreAt > 14f, "driven too far up the land");
                var bow = g.State.At + (isle - g.State.At).normalized * 1.9f; var l = g.Plan.Island.ToLocal(bow); Is(g.Plan.Shape.Height(l.x, l.y) > -0.95f, "stepping off into deep water") /* to the waist at most: a rock may stop her a little further out */;
                bool shoved = a % 60 == 30; if (shoved) Is(g.Do(new LegAsk { Deed = LegDeed.PushOff }, 0), "can't push off");
                float u = 0; var away = isle + Chart2.Dir(Chart2.Heading(g.State.At - isle)) * (g.Plan.Shape.LandRadius + 45f);
                while (u < 60 && Chart2.Dist(g.State.At, isle) < shoreAt + 6f) { g.Step(beat, shoved && u < 3f ? new LegAsk { Aboard = true } : Towards(g.State, away, -1), default); u += beat; }
                Is(u < 25, $"a landing that can't be left, {a} degrees"); off.Add(u);
            }
            // Out to sea and on: she always comes round.
            {
                var g = Leg.Lead(seed, None, None, null); float far = 0; for (int i = 0; i < 900 * 10; i++) { g.Step(0.1f, Towards(g.State, g.Plan.Island.At - Chart2.Dir(k * 40) * 5000f, -1), Towards(g.State, g.Plan.Island.At - Chart2.Dir(k * 40) * 5000f, 1)); far = MathF.Max(far, Chart2.Dist(g.State.At, g.Plan.Island.At)); }
                Is(far < 560, "she can be lost at sea");
            }
        }
        Console.WriteLine($"one captain, bare hands, straight there: median {Median(one):0} s, {one[0]:0}-{one[^1]:0}; two: median {Median(two):0} s, {two[0]:0}-{two[^1]:0}; picking up everything: median {Median(all):0} s, {all[0]:0}-{all[^1]:0}");
        Console.WriteLine($"off the beach again: median {Median(off):0.0} s, slowest {off[^1]:0.0}, {off.Count} landings");
        Feel(); Same();
        foreach (var s in seen) Console.WriteLine($"  {s.Value} x {s.Key}");
        Console.WriteLine($"leg: {checks} checks, {wrong} wrong"); return wrong == 0;
    }

    /// What it feels like in the hands, in numbers.
    static void Feel()
    {
        LegState Open() { var s = LegState.New(); s.Ride = 0.8f; return s; }
        LegAsk Hold(int side, float p, float t) => new LegAsk { Aboard = true, Paddling = true, Side = (sbyte)side, Push = p, Turn = t };
        void Run(ref LegState s, LegAsk a, LegAsk b, float t) { for (float u = 0; u < t; u += 1 / 60f) LegMotion.Step(ref s, a, b, 1 / 60f); }
        var one = Open(); float peak = 0, low = 9; Run(ref one, Hold(-1, 1, 0), default, 12); float yaw = one.Heading, x = one.At.x; for (int i = 0; i < 300; i++) { LegMotion.Step(ref one, Hold(-1, 1, 0), default, 1 / 60f); float v = one.Velocity.magnitude; peak = MathF.Max(peak, v); low = MathF.Min(low, v); }
        Is(MathF.Abs(one.Heading) < 6 && MathF.Abs(one.At.x) < 1.2f, "one captain can't hold a straight line"); Is(peak - low < 0.35f, "she lurches with each stroke");
        var two = Open(); Run(ref two, Hold(-1, 1, 0), Hold(1, 1, 0), 15); Is(two.Velocity.magnitude > (low + peak) * 0.5f * 1.2f, "two aren't faster"); Is(MathF.Abs(two.Heading) < 1f, "two on opposite sides don't go straight");
        float Quarter(int side, float way) { var s = Open(); float t = 0; while (MathF.Abs(s.Heading) < 90 && t < 60) { LegMotion.Step(ref s, Hold(side, 0, way), default, 1 / 60f); t += 1 / 60f; } return t; }
        float easy = Quarter(-1, 1), hard = Quarter(1, 1); Is(easy < hard && hard < 9, "turning is wrong");
        var back = Open(); Run(ref back, Hold(1, -1, 0), default, 12); Is(back.At.y < -4, "can't back her"); var let = one; Run(ref let, default, default, 4); Is(let.Velocity.magnitude < one.Velocity.magnitude * 0.62f && let.Velocity.magnitude > 0.1f, "she should glide and slow");
        // Aim: pushed anywhere, she ends up going there.
        for (int a = 0; a < 360; a += 15) { var s = Open(); var to = Chart2.Dir(a); for (float t = 0; t < 25; t += 1 / 60f) { LegMotion.Aim(to, s.Heading, out float p, out float q); LegMotion.Step(ref s, Hold(-1, p, q), default, 1 / 60f); } Is(MathF.Abs(Chart2.Turn(Chart2.Heading(s.Velocity), a)) < 6, "she doesn't go where the stick points"); }
        // An oar is clearly faster than a hand, and two are twice as fast as one: with or without it, laden or not, in time with each other or not.
        float Fast(bool oar, float ride, int captains, float late, int side2) { var s = Open(); s.Oar = oar; s.Ride = ride; Run(ref s, Hold(-1, 1, 0), default, late); Run(ref s, Hold(-1, 1, 0), captains == 2 ? Hold(side2, 1, 0) : default, 16); float way = 0; int n = (int)(LegMotion.StrokeSeconds * 60) * 6; for (int i = 0; i < n; i++) { LegMotion.Step(ref s, Hold(-1, 1, 0), captains == 2 ? Hold(side2, 1, 0) : default, 1 / 60f); way += s.Velocity.magnitude; } return way / n; }
        foreach (float ride in new[] { 0f, 0.8f, 3f })
        {
            float hand = Fast(false, ride, 1, 0, 1), wood = Fast(true, ride, 1, 0, 1); Is(wood > hand * 1.17f && wood < hand * 1.22f, "an oar should be about a fifth faster than a hand"); if (ride == 0.8f) Console.WriteLine($"one with a hand {hand:0.00} m/s, with an oar {wood:0.00}");
            foreach (bool oar in new[] { false, true }) foreach (float late in new[] { 0f, 0.3f, 0.6f, 0.9f }) foreach (int side in new[] { -1, 1 }) { float both = Fast(oar, ride, 2, late, side), k = both / (oar ? wood : hand); Is(k > 1.41f && k < 1.5f, "two should be about 45% faster than one"); if (ride == 0.8f) Console.WriteLine($"  two, oar {oar}, {late:0.0} s behind, side {side}: {both:0.00}, {k:0.00} times one"); }
        }
        Console.WriteLine($"feel: one {low:0.00}-{peak:0.00} m/s, two {two.Velocity.magnitude:0.00}; a quarter turn {easy:0.0} s on the near side, {hard:0.0} s sweeping");
    }

    /// Replaying the last few steps gives exactly what the leader has, which is what a guest's own paddling leans on.
    static void Same()
    {
        var g = Leg.Lead(99, None, None, null); var a = new LegAsk { Aboard = true, Paddling = true, Side = -1, Push = 1, Turn = 0.3f };
        for (int i = 0; i < 200; i++) g.Step(1 / 60f, a, default); var s = LegState.New(); s.CopyFrom(g.State);
        for (int i = 0; i < 12; i++) { g.Step(1 / 60f, a, default); LegMotion.Step(ref s, a, default, 1 / 60f); }
        Is(Chart2.Dist(s.At, g.State.At) < 0.02f && MathF.Abs(s.Heading - g.State.Heading) < 0.1f, "a replayed stroke isn't the same stroke");
        long before = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 3000; i++) { g.Step(1 / 60f, a, default); s.CopyFrom(g.State); } long made = GC.GetAllocatedBytesForCurrentThread() - before;
        Console.WriteLine($"garbage: {made / 3000.0:0.0} bytes a step"); Is(made < 3000 * 40, "garbage every step");
    }
}
