using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Ahoy;
using Ahoy.AtSea;

/// Sailing on from the first island to the second, by pretend captains. "SeaTests onward N [bigger]", and "SeaTests crossing out.json seed" for the picture.
static class OnwardTests
{
    static int checks, wrong; static readonly Dictionary<string, int> seen = new Dictionary<string, int>();
    static void Is(bool ok, string what, string more = "") { checks++; if (ok) return; wrong++; seen.TryGetValue(what, out int n); seen[what] = n + 1; if (n < 3) Console.WriteLine("  WRONG " + what + " " + more); }
    static LegAsk Towards(in LegState s, Vector2 to, int side) { LegMotion.Aim((to - s.At).normalized, s.Heading, out float p, out float t); return new LegAsk { Aboard = true, Paddling = true, Side = (sbyte)side, Push = p, Turn = t }; }
    const float Beat = 1f / 60f; static readonly string[] None = new string[0];
    static readonly LegMore More = LegMore.WashedUp | LegMore.Cairns | LegMore.Crew | LegMore.Fire | LegMore.Crabs | LegMore.Shark | LegMore.Making;

    /// First to the corner, then straight there. Gives back the seconds, or -1.
    static float Sail(Leg g, Vector2[] by, int captains, float most, Func<bool> done, Action each = null, bool two = false, int start = 0)
    {
        int k = start; for (float t = 0f; t < most; t += Beat)
        {
            if (done()) return t; while (k + 1 < by.Length && Chart2.Dist(g.State.At, by[k]) < 10f) k++;
            g.Step(Beat, Towards(g.State, by[k], -1), captains > 1 ? Towards(g.State, by[k], 1) : two ? new LegAsk { Aboard = false } : default); each?.Invoke();
        }
        return done() ? most : -1f;
    }
    /// She breaks up here and now: are they on dry sand of that island afterwards, with no raft?
    static bool Wrecks(Leg g, Find isle) { int had = g.Voyage.Lost; g.Voyage.Timbers.Broken = true; g.Step(Beat, default, default); return g.Voyage.Lost == had + 1 && !g.State.Frame.Any && isle.Off(g.State.At) < 0f && g.Plan.Island.Off(g.State.At) < 0f; }
    static string Mid(List<float> l) { l.Sort(); return l.Count == 0 ? "-" : $"{l[l.Count / 2]:0} s ({l[0]:0}-{l[^1]:0})"; }
    static List<string> Left(string[] haul) => ItemCatalog.All.Select(d => d.Id).Where(i => !haul.Contains(i)).ToList();

    public static bool Run(int seeds)
    {
        checks = wrong = 0; seen.Clear(); IslandShape.Bigger = true; var took = new[] { new List<float>(), new List<float>(), new List<float>(), new List<float>() }; var both = new List<float>(); var finds = new SortedDictionary<string, int>(); var ups = new List<float>(); var gaps = new List<float>(); var had1 = new List<float>(); int seenFrom = 0, onBeach = 0;
        for (int n = 0; n < seeds; n++)
        {
            uint seed = (uint)n * 7919u + 11u, on = seed | LegPlan.GoesOn; var plain = new LegPlan(seed); var p = new LegPlan(on); var q = p.Onward(); string at = "seed " + seed;
            // The first crossing is what it always was, and every PC lays out the same.
            Is(plain.Other == null && plain.Afloat == 3 && Same(plain.Island, p.Island) && plain.Way == p.Way, "the first island is another one", at); for (int i = 0; i < 3; i++) Is(Chart2.Dist(plain.PieceAt(i, 7f), p.PieceAt(i, 7f)) == 0f, "other things afloat on the first crossing", at);
            var fresh = new LegPlan(q.Seed); Is(Same(fresh.Island, q.Island) && Same(p.Other, q.Island) && Same(q.Other, p.Island) && fresh.Way == q.Way && fresh.Chart.FirstHeading == p.Chart.FirstHeading && Same(new LegPlan(on).Other, p.Other), "the plan depends on how it was come by", at);
            for (int i = 0; i < p.Afloat; i++) { Is(Chart2.Dist(p.PieceAt(i, 3f), q.PieceAt(i, 3f)) == 0f, "what floats jumps when the second takes over", at); if (i > 2) Is(p.Off(p.PieceAt(i, 0f)) > 12f, "something afloat too near the land", at); }
            var shape = p.Chart.Shape(p.Other); foreach (var o in shape.Props) Is(HasModel(o.Name), "no model for " + o.Name); float gap = 999f; for (int a = 0; a < 360; a += 3) { var e = p.Other.At + Chart2.Dir(a) * p.Other.Radius; gap = MathF.Min(gap, p.Island.Off(e)); } gaps.Add(gap); Is(gap > LegPlan.Arrives + LegPlan.NotBack - 4f, "the two are too near each other", $"{at} {gap:0}");
            // Seen from the sand where they land, over nothing but water; and from the hill.
            var eye = p.Island.ToChart(p.Shape.Landing + new Vector2(0f, 3f)); if (Clear(p, eye, 2.8f)) onBeach++; foreach (var s in p.Shape.Spots) if (s.Kind == SpotKind.View && Clear(p, p.Island.ToChart(new Vector2(s.At.x, s.At.z)), s.At.y + 1.6f)) { seenFrom++; break; }

            var outward = p.Island.ToChart(p.Shape.Landing + new Vector2(0f, -24f)); var to = new[] { outward, p.Corner, p.Other.At };
            // Straight past the first, nobody has been ashore: she is carried off again.
            { var g = Leg.Lead(on, None, None, None); float near = 999f; Sail(g, to, 2, 420f, () => g.Plan.AtSecond, () => near = MathF.Min(near, g.Plan.AtSecond ? 0f : g.Plan.Other.Off(g.State.At))); Is(!g.Plan.AtSecond && near > 45f, "got to the second without having been ashore", $"{at} {near:0}"); }
            for (int c = 0; c < 4; c++)
            {
                int captains = c % 2 + 1; bool oar = c > 1; var haul = oar ? new[] { "oar", "water", "keg", "hardtack", "barrel", "rope", "spyglass" } : new[] { "water", "limes", "hooks", "shovel" }; var left = Left(haul); var more = c == 0 ? LegMore.None : More;
                var g = Leg.Lead(on, haul, left, new[] { "oda", "pip" }, more); g.Voyage.Two = captains == 2; if (c == 3) g.Shore.Finish(); g.Voyage.PutLeg(g.Plan.From, g.Plan.Way);
                var f = Leg.Follow(g.State); int tick = 0; void Tell() { if (++tick % 3 == 0) { f.Show(g.State); Is(f.State.Seed == g.State.Seed && f.Plan.Seed == g.Plan.Seed && ReferenceEquals(f.Plan.Shape, f.Plan.Chart.Shape(f.Plan.Island)), "the friend's PC is at the other island"); } }
                float first = Sail(g, new[] { g.Plan.Island.ToChart(g.Plan.Shape.Landing) }, captains, 500f, () => g.State.Aground, Tell); Is(first > 0f, "the first island isn't reached", at); for (int i = 0; i < 600; i++) g.Step(0.1f, default, default);
                if (more != LegMore.None) { var w = new RaftWear(); w[2] = WearStage.Cracked; g.Voyage.WearNow = w; }
                var first3 = c == 3 ? g.Shore.Washed.Select(a => a.Number).Append(g.Voyage.InChest).ToList() : null; if (c == 3) Is(first3.Count > Voyage.Finds + 3, "not less than on the first", at); g.Do(new LegAsk { Deed = LegDeed.PushOff }, 0); LegState before = LegState.New(), after = LegState.New(); bool turned = false; float swam = 0f;
                float t = Sail(g, to, captains, 700f, () => g.Plan.AtSecond && g.State.Aground, () =>
                {
                    if (g.Plan.AtSecond && !turned) { turned = true; after.CopyFrom(g.State); Is(g.Plan.Island.Off(g.State.At) > 60f, "the second takes over too late", at); Is(g.Plan.Other.Off(g.State.At) > LegPlan.NotBack + 5f, "the second takes over too soon", $"{at} {g.Plan.Other.Off(g.State.At):0}"); }
                    else if (!turned) before.CopyFrom(g.State); else swam += Beat; Tell();
                });
                if (!(t > 0f)) { Is(false, "the second isn't reached", $"{at} way {c}: {g.State.At}, off it {g.Plan.Island.Off(g.State.At):0}, second {g.Plan.AtSecond}"); continue; } took[c].Add(t);
                Is(t > 95f && t < 270f, "the crossing isn't about two to four minutes", $"{at} way {c}: {t:0} s");
                // Nothing but the island is different from one step to the next.
                Is(Chart2.Dist(before.At, after.At) < 0.1f && MathF.Abs(before.Heading - after.Heading) < 2f && Chart2.Dist(before.Velocity, after.Velocity) < 0.1f && after.Time - before.Time < 0.05f, "she jumps when the second takes over", at);
                Is(before.Food - after.Food is >= 0f and < 0.01f && before.Water - after.Water is >= 0f and < 0.01f && before.Drinks == after.Drinks && before.Meals == after.Meals && before.Cask == after.Cask && before.Tin == after.Tin && before.Net == after.Net && before.Jug == after.Jug && before.Planks == after.Planks && before.Wood == after.Wood && before.Catch == after.Catch && before.Oar == after.Oar && before.Ride == after.Ride, "cargo, stores and needs don't come along", at);
                if (MathF.Abs(before.Raft.Water - after.Raft.Water) < 0.001f) before.Raft.Water = after.Raft.Water; // a leak goes on running
                Is(before.Wear.Bits == after.Wear.Bits && (more == LegMore.None || after.Wear[2] != WearStage.None) && before.Raft.Equals(after.Raft) && before.Rigs.Equals(after.Rigs) && before.Made == after.Made, "the raft's wear doesn't come along", $"{at} {before.Wear.Bits}/{after.Wear.Bits} rigs {before.Rigs.Equals(after.Rigs)} made {before.Made == after.Made} " + string.Join(" ", typeof(RaftState).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Where(x => !Equals(x.GetValue(before.Raft), x.GetValue(after.Raft))).Select(x => $"{x.Name} {x.GetValue(before.Raft)}->{x.GetValue(after.Raft)}"))); Is(g.Voyage.CrewAboard.Count == 2, "the crew don't come along", at);
                for (int i = 0; i < before.PieceCount; i++) Is(before.Pieces[i].Bit == after.Pieces[i].Bit && before.Pieces[i].Kind == after.Pieces[i].Kind, "what floats is other things now", at); Is((after.More & (LegMore.Cairns | LegMore.Crabs)) == 0 && (after.More | LegMore.Cairns | LegMore.Crabs) == (more | LegMore.Cairns | LegMore.Crabs), "the wrong things are switched on", at);
                Is(g.State.SpotCount == g.Plan.Spots.Length && g.State.SpotCount > 0, "nothing to do on the second", at); var late = Leg.Follow(g.State); Is(late.Plan.AtSecond && Same(late.Plan.Island, g.Plan.Island) && late.Plan.Under(g.State.At, g.State.Heading) == g.Plan.Under(g.State.At, g.State.Heading), "who comes later sees another island", at);
                for (int i = 0; i < g.State.SpotCount; i++) { var k = g.Plan.Shape.Spots[g.Plan.Spots[i]].Kind; Is(k != SpotKind.Spring, "a spring on the second", at); if (k == SpotKind.Fruit) Is(g.Do(new LegAsk { Deed = LegDeed.Spot, Which = (byte)i }, 0), "no fruit on the bush", at); }
                if (c == 3)
                {
                    g.Shore.Finish(); var w = g.Shore.Washed; had1.Add(w.Count); Is(w.Count == Voyage.Finds, "not three things on the second", $"{at} {w.Count}"); if (w.Count == 0) continue; var best = ItemCatalog.All[w[0].Number].Id; finds.TryGetValue(best, out int m); finds[best] = m + 1; ups.Add(w[0].At.y);
                    Is(Array.IndexOf(new[] { "sailcloth", "rope", "tar", "hammer", "net", "saw", "barrel", "pot", "shovel", "lantern" }, best) >= 0, "nothing useful on the second", best); foreach (var a in w) { Is(g.Shore.Reached(a.At.x, a.At.z) && a.At.y > 0.5f, "a thing nobody can walk to", at); Is(!first3.Contains(a.Number), "a thing that lay on the first lies there too", at); Is(!haul.Contains(ItemCatalog.All[a.Number].Id), "a thing they have with them lies there too", at); }
                }
                // Off again, and back the way they came: she isn't let.
                if (c == 1 || c == 3) { g.Do(new LegAsk { Deed = LegDeed.PushOff }, 0); float near = 999f; Sail(g, new[] { p.Corner, p.Island.At }, 2, 300f, () => false, () => near = MathF.Min(near, p.Island.Off(g.State.At))); Is(near > 3f && g.Plan.AtSecond, "back at the first, which isn't ready for them", $"{at} {near:0}"); }
                // Broken up, she always comes to lie on the beach of the island they are at, whichever way she pointed.
                if (g.Voyage.Timbers != null) for (int a = 0; a < 360; a += 60) { g.Voyage.PutLeg(g.Plan.Island.At + Chart2.Dir(a) * (g.Plan.Island.Radius + 15f), a); Is(Wrecks(g, g.Plan.Island), "wrecked, they aren't on the beach", $"{at} {a}"); }
            }
            // One of two stays on the sand: the other gets no further than the water between.
            {
                var g = Leg.Lead(on, new[] { "oar" }, None, None, LegMore.None); g.Voyage.Two = true; g.Voyage.PutLeg(g.Plan.From, g.Plan.Way); Sail(g, new[] { g.Plan.Island.At }, 2, 400f, () => g.State.Aground); g.Do(new LegAsk { Deed = LegDeed.PushOff }, 0); float near = 999f;
                Sail(g, to, 1, 420f, () => g.Plan.AtSecond, () => near = MathF.Min(near, g.Plan.AtSecond ? 0f : g.Plan.Other.Off(g.State.At)), true); Is(!g.Plan.AtSecond && near > 45f, "sailed on without the friend", $"{at} {near:0}");
                // Fetched, they get there together after all.
                float back = Sail(g, new[] { p.Corner, p.Island.At }, 1, 400f, () => g.State.Aground, null, true); Is(back > 0f, "can't fetch the friend", at); g.Do(new LegAsk { Deed = LegDeed.PushOff }, 0); float t = Sail(g, to, 2, 500f, () => g.Plan.AtSecond && g.State.Aground, null, false, 1); Is(t > 0f, "not even together", at); if (t > 0) both.Add(t);
            }
            // Wrecked on the first crossing, or between the two, the first has them.
            { var g = Leg.Lead(on, None, None, None, More); for (int a = 0; a < 360; a += 45) { g.Voyage.PutLeg(p.Corner + Chart2.Dir(a) * 20f, a); Is(Wrecks(g, p.Island), "wrecked, they aren't on the first beach", at); } }
        }
        gaps.Sort(); ups.Sort(); Console.WriteLine($"from the first beach to the second: one by hand {Mid(took[0])}, two by hand {Mid(took[1])}, one with an oar {Mid(took[2])}, two with oars {Mid(took[3])}; having fetched the friend {Mid(both)}");
        Console.WriteLine($"water between the two at the narrowest {gaps[0]:0}-{gaps[^1]:0} m; the second in sight from the landing on {onBeach} of {seeds}, from the hill on {seenFrom}"); Console.WriteLine($"the useful thing lies {ups[0]:0.0}-{ups[^1]:0.0} m up (middle {ups[ups.Count / 2]:0.0}): " + string.Join(", ", finds.Select(k => $"{k.Key} x{k.Value}")));
        foreach (var s in seen) Console.WriteLine($"  {s.Value} x {s.Key}"); Console.WriteLine($"onward: {checks} checks, {wrong} wrong"); return wrong == 0;
    }
    static bool Same(Find a, Find b) => a.Id == b.Id && Chart2.Dist(a.At, b.At) == 0f && a.Facing == b.Facing && a.Seed == b.Seed && a.Island == b.Island;
    static string models; static bool HasModel(string name) { if (models == null) { var d = AppContext.BaseDirectory; models = Environment.GetEnvironmentVariable("AHOY_MODELS") ?? ""; } return models == "" || System.IO.File.Exists(System.IO.Path.Combine(models, name + ".fbx")); }
    /// The upper half of the second's rock can be made out from there.
    static bool Clear(LegPlan p, Vector2 eye, float high)
    {
        var top = p.Other.At; float up = p.Chart.Shape(p.Other).Top * 0.5f, far = Chart2.Dist(eye, top); for (float d = 1f; d < far - 30f; d += 1f) { var q = eye + (top - eye) * (d / far); if (p.Island.Off(q) > 0f) continue; var l = p.Island.ToLocal(q); if (p.Shape.Height(l.x, l.y) > high + (up - high) * d / far) return false; } return true;
    }

    /// Heights of both islands, where she went alone and with two, and what floats: for tools/sea/crossing.py.
    public static void Export(string file, uint seed)
    {
        IslandShape.Bigger = true; var p = new LegPlan(seed | LegPlan.GoesOn); var q = p.Onward(); var c = System.Globalization.CultureInfo.InvariantCulture; string N(float v) => v.ToString("0.##", c); var o = new System.Text.StringBuilder("{");
        void Land(string name, Find f, IslandShape s) { int h = (int)MathF.Ceiling(f.Radius) + 6; o.Append($"\"{name}\":{{\"x\":{N(f.At.x)},\"z\":{N(f.At.y)},\"facing\":{N(f.Facing)},\"half\":{h},\"landing\":[{N(f.ToChart(s.Landing).x)},{N(f.ToChart(s.Landing).y)}],\"trees\":[{string.Join(",", s.Props.Where(t => t.Name.Contains("palm") || t.Name.Contains("tree")).Select(t => { var w = f.ToChart(new Vector2(t.At.x, t.At.z)); return $"[{N(w.x)},{N(w.y)}]"; }))}],\"h\":["); for (int z = -h; z <= h; z++) for (int x = -h; x <= h; x++) o.Append(N(s.Height(x, z))).Append(z == h && x == h ? "]}," : ","); }
        Land("first", p.Island, p.Shape); Land("second", q.Island, q.Shape); o.Append("\"afloat\":[" + string.Join(",", Enumerable.Range(0, p.Afloat).Select(i => $"[{N(p.PieceAt(i, 0).x)},{N(p.PieceAt(i, 0).y)},{p.KindOf(i, -1)}]")) + "],");
        for (int k = 1; k <= 2; k++)
        {
            var g = Leg.Lead(p.Seed, k == 1 ? None : new[] { "oar" }, None, None); g.Voyage.Two = k == 2; var way = new List<string>(); float next = 0; void Mark() { if (g.State.Time < next) return; next = g.State.Time + 2f; way.Add($"[{N(g.State.At.x)},{N(g.State.At.y)},{N(g.State.Time)},{(g.Plan.AtSecond ? 1 : 0)}]"); }
            Sail(g, new[] { p.Island.ToChart(p.Shape.Landing) }, k, 500f, () => g.State.Aground, Mark); float off = g.State.Time; g.Do(new LegAsk { Deed = LegDeed.PushOff }, 0); Sail(g, new[] { p.Island.ToChart(p.Shape.Landing + new Vector2(0f, -24f)), p.Corner, p.Other.At }, k, 700f, () => g.Plan.AtSecond && g.State.Aground, Mark);
            o.Append($"\"way{k}\":[{string.Join(",", way)}],\"off{k}\":{N(off)},\"there{k}\":{N(g.State.Time)},");
        }
        o.Append($"\"arrives\":{N(LegPlan.Arrives)},\"notback\":{N(LegPlan.NotBack)}}}"); System.IO.File.WriteAllText(file, o.ToString());
    }
}
