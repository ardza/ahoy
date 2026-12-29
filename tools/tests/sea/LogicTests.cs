using System;
using System.Collections.Generic;
using System.Linq;
using Ahoy.AtSea;
using UnityEngine;

/// Small, exact checks of each part on its own.
static class LogicTests
{
    static int bad, done;
    static void Check(bool ok, string what) { done++; if (!ok) { bad++; Console.WriteLine("  WRONG: " + what); } }

    public static bool Run()
    {
        Console.WriteLine("== Logic"); bad = done = 0;
        Chart(); Weight(); Sites(); Body(); Book(); First(); Saves(); Cargo();
        Console.WriteLine($"{done} checks, {bad} wrong"); return bad == 0;
    }

    static void Chart()
    {
        // The same seed asked in a different order gives the same world.
        for (uint seed = 1; seed <= 40; seed++)
        {
            var a = new SeaChart(seed); var b = new SeaChart(seed); var la = new List<Find>(); var lb = new List<Find>();
            for (int z = -8; z < 8; z++) for (int x = -8; x < 8; x++) { var f = a.InChunk(x, z); if (f != null) la.Add(f); }
            for (int x = 7; x >= -8; x--) for (int z = 7; z >= -8; z--) { var f = b.InChunk(x, z); if (f != null) lb.Add(f); }
            string S(IEnumerable<Find> l) => string.Join("|", l.OrderBy(f => f.Id).Select(f => $"{f.Id} {f.Look} {f.At.x:0.00} {f.At.y:0.00} {f.Seed}"));
            Check(S(la) == S(lb), $"seed {seed}: world depends on the order it is asked in"); foreach (var f in la) if (f.Id >= 0 || true) Check(a.ById(f.Id) == f, "id does not lead back");
            // No two islands' water overlap, and nothing sits on an island.
            var all = la.Concat(a.FirstDay).ToList();
            for (int i = 0; i < all.Count; i++) for (int j = i + 1; j < all.Count; j++) { float d = Chart2.Dist(all[i].At, all[j].At); if (d < all[i].Radius + all[j].Radius + 25) Check(false, $"seed {seed}: {all[i].Kind} and {all[j].Kind} only {d:0} m apart"); if (d < 380 && all[i].Look == all[j].Look && all[i].Look != 0 && all[i].Id >= 0 && all[j].Id >= 0 ) near++; pairs++; }
            // A large island within reach of anywhere.
            for (int k = 0; k < 20; k++) { var p = Chart2.Dir(k * 18) * (k * 120f); float best = all.Where(f => f.Kind == FindKind.LargeIsland).Min(f => Chart2.Dist(f.At, p)); far = MathF.Max(far, best); }
        }
        Console.WriteLine($"  chart: 40 seeds the same in any order; look-alikes within 380 m of each other: {near}; furthest any sampled point is from a large island: {far:0} m");
        { var q = new SeaChart(8); var f = q.FirstDay[5]; IslandShape s = null; for (int i = 0; i < 400 && s == null; i++) { s = q.ShapeSoon(f); System.Threading.Thread.Sleep(5); } var t = new SeaChart(8).Shape(f); Check(s != null && s == q.Shape(f) && s.Top == t.Top && s.Height(12, 7) == t.Height(12, 7) && s.Props.Count == t.Props.Count, "an island laid out in the background differs"); }
        var c = new SeaChart(3); float worst = 0; for (int i = 0; i < 20000; i++) { var p = new Vector2(i % 200 * 13f - 1300, i / 200 * 26f - 1300); worst = MathF.Max(worst, (c.Current(p, 100) - c.Current(p + new Vector2(0.5f, 0), 100)).magnitude); }
        Check(worst < 0.3f, $"current jumps by {worst:0.00} m/s in half a metre");
        for (int s = 0; s < 200; s++) { var w = new Weather((uint)s); float storm = -1; for (float t = 0; t < 1800; t += 5) if (w.At(t).Sky == Sky.Storm) { storm = t; break; } Check(storm >= 600 && storm < 1800, $"first storm at {storm}"); for (float t = 600; t < 6000; t += 0.5f) { var q = w.At(t); if (q.StormTime >= 0 && w.At(t - 1).StormTime < 0) Check(w.At(t - 30).Sky == Sky.StormComing, "a storm without warning"); } }
    }
    static int near, pairs; static float far;

    static void Weight()
    {
        Console.WriteLine("  ride                       bare 0.0  light 0.3  even 1.0  laden 1.6  sunk 2.2");
        float[] rides = { 0f, 0.3f, 1f, 1.6f, 2.2f }; var chart = new SeaChart(9); Vector2 open = default;
        for (int i = 1; i < 400; i++) { open = Chart2.Dir(i * 47f) * (i * 9f); if (chart.IslandAt(open, 160f) == null) break; }
        RaftNav Fresh(float h = 0) => new RaftNav { At = open, Heading = h, Velocity = chart.Current(open, 0) };
        float Top(float ride, float wind, bool oar) { var n = Fresh(); bool l = false; for (float t = 0; t < 60; t += 0.02f) { l = !l; var h = new RaftHands { Sail = wind > 0 ? 1 : 0, StrokeLeft = wind == 0 && l, StrokeRight = wind == 0 && !l }; n.At = open; n.Heading = 0; n.Step(0.02f, h, chart, 0, new Vector2(0, wind), ride, true, oar); } return n.SpeedThroughWater; }
        float Until(float ride, Func<RaftNav, bool> stop, RaftHands h, float wind, float v0 = 0) { var n = Fresh(); n.Velocity += new Vector2(0, v0); for (float t = 0; t < 60; t += 0.02f) { n.At = open; n.Step(0.02f, h, chart, 0, new Vector2(0, wind), ride, true, true); if (stop(n)) return t; } return 60; }
        float Lee(float ride) { var n = Fresh(90); for (float t = 0; t < 60; t += 0.02f) { n.At = open; n.Heading = 90; n.Step(0.02f, default, chart, 0, new Vector2(0, 9), ride, false, false); } return (n.Velocity - chart.Current(open, 0)).magnitude; }
        void Row(string name, Func<float, float> f, int sign, string form = "0.00") { var v = rides.Select(f).ToArray(); Console.WriteLine($"  {name,-26}" + string.Join(" ", v.Select(q => q.ToString(form).PadLeft(9)))); if (sign != 0) Check((v[4] - v[1]) * sign > 0, name + " goes the wrong way"); }
        Row("paddle with an oar, m/s", r => Top(r, 0, true), -1); Row("paddle with hands, m/s", r => Top(r, 0, false), -1);
        Row("sail, light air 3 m/s", r => Top(r, 3, true), -1); Row("sail, breeze 6 m/s", r => Top(r, 6, true), -1); Row("sail, storm wind 11 m/s", r => Top(r, 11, true), -1);
        Row("seconds to 1 m/s, breeze", r => Until(r, n => n.SpeedThroughWater > 1, new RaftHands { Sail = 1 }, 6), 1, "0.0"); Row("seconds to turn 90", r => Until(r, n => MathF.Abs(n.Heading) > 90, new RaftHands { Steer = 1 }, 0, 1), 1, "0.0");
        Row("seconds 1.5 to 0.4 m/s", r => Until(r, n => n.SpeedThroughWater < 0.4f, default, 0, 1.5f), 1, "0.0"); Row("pushed sideways, 9 m/s", Lee, -1);
        // Reef: share of the day the raft floats over the lowest part of the coral outside the gap.
        var isle = chart.FirstDay.First(f => f.Kind == FindKind.SmallIsland); var sh = chart.Shape(isle);
        Row("reef passable, % of day", r => { int ok = 0; for (int i = 0; i < 600; i += 5) { float tide = new SeaClock(i).Tide; int open2 = 0; for (int a = 0; a < 360; a += 3) { float hi = -99; for (float d = sh.LandRadius; d < isle.Radius; d += 0.5f) { var p = Chart2.Dir(a) * d; if (sh.Shore(p.x, p.y) < -5f) hi = MathF.Max(hi, sh.Height(p.x, p.y)); } if (tide - hi > RaftNav.DraughtOf(r)) open2++; } if (open2 > 60) ok++; } return ok * 100f / 120; }, -1, "0");
        // A storm of size 0.7, steered with ordinary care.
        float Boards(float r) { var d = new Rng(5); float n = 0; for (int i = 0; i < 4000; i++) { var hull = new RaftHull(); n += hull.Wave(0.7f, 0.5f, RaftNav.LightOf(r), RaftNav.HeavyOf(r), false, ref d); } return n / 4000; }
        Row("boards hit per storm wave", Boards, -1); Row("thrown off course, deg/s", r => 0.7f * (14 + 42 * RaftNav.LightOf(r)) * (1 - 0.8f * RaftNav.HeavyOf(r)), -1, "0"); Row("stumble per wave, %", r => 50 * 0.7f * RaftNav.LightOf(r), 0, "0"); Row("wave over the deck, %", r => 90 * RaftNav.HeavyOf(r), 1, "0"); Row("shark takes board whole, %", r => 100 * (1 - 0.45f * RaftNav.HeavyOf(r)) * (1 - 0.6f * RaftNav.HeavyOf(r)), -1, "0");
        Check(RaftNav.RideOf(14, 16, 0) < RaftNav.RideOf(14, 12, 0), "more boards do not lift her"); Check(RaftNav.RideOf(14, 12, 1) < RaftNav.RideOf(14, 12, 0), "a float does not lift her");
        for (float r = 0.62f; r < 1.09f; r += 0.05f) Check(RaftNav.LightOf(r) < 0.02f && RaftNav.HeavyOf(r) < 0.02f, "the middle is not forgiving at " + r);
    }

    sealed class Hand : IFindVisitor
    {
        public HashSet<string> Got = new(); public List<Loot> Loot = new(); public float Hurts, Splashes; public string Drowned; public int Crew { get; set; } public float Vigour => 1; public bool Dark { get; set; } public Vector2 RaftAt { get; set; } public Vector2 NearestLand => new Vector2(500, 0);
        public bool Has(string i) => Got.Contains(i); public bool Spend(string i) => Got.Remove(i); public void Gain(Loot l) => Loot.Add(l); public void Hurt(float a, string by) => Hurts += a; public void Soak() { } public void Splash(float a) => Splashes += a; public void LoseBoard(string by) { } public void Drown(string by) => Drowned = by; public void Cue(string id) { }
    }

    static void Sites()
    {
        Find F(FindKind k, Ship s = Ship.Widow, uint seed = 4) => new Find { Id = 1, Kind = k, Ship = s, Seed = seed };
        float Go(FindSite s, Hand v, Func<FindHands> h, float secs = 200) { float t = 0; while (t < secs && !s.Done && v.Drowned == null) { s.Step(0.05f, v, h()); t += 0.05f; } return t; }
        // Leavings: three ways, each works.
        foreach (var way in new[] { Way.Rope, Way.Reach, Way.Swim })
        {
            var v = new Hand(); if (way == Way.Rope) v.Got.Add("rope"); var s = new DriftSite(F(FindKind.Leavings), 0); float tick = 0;
            float t = Go(s, v, () => { int n = s.Nearest(v.RaftAt); if (n < 0) return default; if (way == Way.Reach) v.RaftAt = s.Find.At + s.Pieces[n].Off; tick += 0.05f; for (int i = 0; i < s.Pieces.Count; i++) if (s.Pieces[i].State is Bob.Looped or Bob.Swimming) n = i; return new FindHands { Way = way, Pick = n, Aim = 1, Strike = tick % 1 < 0.05f, Work = way != Way.Rope || !s.SwellPulls }; });
            Check(s.Done && v.Loot.Count == s.Pieces.Count, $"leavings by {way}: {v.Loot.Count} of {s.Pieces.Count} in {t:0} s"); Check((v.Splashes > 0) == (way == Way.Swim), "only swimming should stir the shark");
        }
        { var v = new Hand(); v.Got.Add("rope"); var s = new DriftSite(F(FindKind.Leavings), 0); bool slipped = false; for (float t = 0; t < 60; t += 0.05f) { var p = s.Pieces[0]; bool was = p.State == Bob.Looped; s.Step(0.05f, v, new FindHands { Way = Way.Rope, Pick = 0, Aim = 1, Strike = p.State == Bob.Adrift, Work = true }); slipped |= was && p.State == Bob.Adrift; if (p.State == Bob.Aboard) break; } Check(slipped || s.Pieces[0].State == Bob.Aboard, "hauling against the swell never ends"); }
        // Wrecks: every cabin can be emptied with nothing but hands, by someone who turns back in time.
        foreach (Ship ship in Enum.GetValues(typeof(Ship)))
            foreach (bool rope in new[] { false, true })
            {
                var v = new Hand(); if (rope) v.Got.Add("rope"); var s = new WreckSite(F(FindKind.Wreck, ship), 0); bool back = false; float up = 0;
                Go(s, v, () => { if (s.State == DiveState.Surface) { back = false; up += 0.05f; if (up < 8) return default; up = 0; return new FindHands { Swim = 1 }; } if (s.Next < 0 || s.Air < s.In / ((rope ? 2.1f : 0.7f) * (ship == Ship.Chairs ? 0.75f : 1f)) + 0.5f) back = true; if (back) return new FindHands { Swim = -1 }; float to = s.Things[s.Next].At - s.In; return MathF.Abs(to) > 0.5f ? new FindHands { Swim = MathF.Sign(to) } : new FindHands { Work = true }; }, 600);
                Check(v.Drowned == null && v.Loot.Count >= s.Things.Length - (rope ? 0 : 2), $"{ship} {(rope ? "roped" : "bare")}: {v.Loot.Count} of {s.Things.Length}, {s.Dives} dives");
            }
        { var v = new Hand(); var s = new WreckSite(F(FindKind.Wreck, Ship.Chairs), 0); Go(s, v, () => new FindHands { Swim = s.In < 8 ? 1 : 0, Work = s.In >= 8 }); Check(v.Drowned != null, "greed without a rope should drown"); v = new Hand { Crew = 1 }; v.Got.Add("rope"); s = new WreckSite(F(FindKind.Wreck, Ship.Chairs), 0); for (float t = 0; t < 40; t += 0.05f) s.Step(0.05f, v, new FindHands { Swim = s.In < 8 ? 1 : 0, Work = s.In >= 8 }); Check(v.Drowned == null && v.Hurts > 0, "a rope and a friend should save you"); }
        // The door: four ways.
        foreach (var (way, item) in new[] { (Way.Force, ""), (Way.Hammer, "hammer"), (Way.Lever, "oar"), (Way.Keg, "keg") })
        {
            var v = new Hand(); v.Got.Add(item); var s = new JamSite(F(FindKind.SaintOrla), 0); float t = Go(s, v, () => new FindHands { Way = way, Work = true, StandClear = true, Strike = way != Way.Hammer || s.Beat > 0.8f });
            Check(s.Done, $"door by {way} not open in {t:0} s"); Console.WriteLine($"  Saint Orla by {way,-6}: {t,3:0} s, hurt {v.Hurts:0.0}, things out {v.Loot.Count}");
        }
        { var v = new Hand(); v.Got.Add("keg"); var s = new JamSite(F(FindKind.SaintOrla), 0); Go(s, v, () => new FindHands { Way = Way.Keg, Work = true, Strike = true }); Check(v.Hurts > 2, "standing by the keg should hurt"); }
        for (int m = 0; m < 256; m++) { var s = new JamSite(F(FindKind.SaintOrla), m); if ((m & 0x7f) < 127) Check(!s.Done, "a shut door reloads open"); }
        // The whale: casks, cut loose, towed.
        { var v = new Hand(); var s = new WhaleSite(F(FindKind.Whale), 0); float t = Go(s, v, () => new FindHands { Strike = s.State == WhaleState.Resting && s.Easy, Way = s.State == WhaleState.Free ? Way.Reach : Way.None, Work = true }); Check(s.Freed && v.Hurts == 0, "patient cutting should not hurt"); v = new Hand(); v.Got.Add("rope"); s = new WhaleSite(F(FindKind.Whale), 0); bool towed = false; Go(s, v, () => { towed |= s.State == WhaleState.Towing; return new FindHands { Way = s.TiedOn ? Way.None : Way.Rope, Work = true, Strike = s.TiedOn && s.Easy && s.State == WhaleState.Resting }; }, 400); Check(towed, "tied on, she should tow"); v = new Hand(); s = new WhaleSite(F(FindKind.Whale), 0); Go(s, v, () => new FindHands { Way = Way.Reach, Work = true }); Check(!s.Freed && v.Loot.Count == 3, "her casks can be taken"); }
        // The other raft.
        { var v = new Hand { Dark = true }; var s = new OtherRaftSite(F(FindKind.OtherRaft), 0); int i = 0; float t = Go(s, v, () => s.State == GhostState.Aboard ? s.Looked == 7 && s.Took ? new FindHands { Swim = -1 } : new FindHands { Work = true, Pick = s.Took ? (s.Looked & 1) == 0 ? 0 : (s.Looked & 2) == 0 ? 1 : 2 : 9 } : new FindHands { Way = Way.Jump, Strike = s.GapNow < 1 }); Check(s.Done && v.Loot.Count == 1 && s.Looked == 7, "the other raft"); v = new Hand { Dark = true }; s = new OtherRaftSite(F(FindKind.OtherRaft), 0); for (float q = 0; q < 30; q += 0.05f) { if (q > 10) v.Dark = false; s.Step(0.05f, v, new FindHands { Way = Way.Jump, Strike = s.GapNow < 1 }); } Check(s.State == GhostState.Gone && s.Done, "it should be gone by day"); i++; }
        { var v = new Hand { RaftAt = new Vector2(0, 10) }; var s = new FogSite(F(FindKind.FogBank), 0); s.Step(0.05f, v, default); Check(s.State == FogState.Lost, "in the fog"); v.RaftAt = new Vector2(0, 11); for (float t = 0; t < 20; t += 0.05f) s.Step(0.05f, v, default); Check(!s.Done, "the heart of the fog should not open without the Bell"); v.Got.Add("bell"); for (float t = 0; t < 1; t += 0.05f) s.Step(0.05f, v, new FindHands { Way = Way.Bell, Strike = true }); Check(s.HeartFound, "the Bell should open the fog"); }
        foreach (FindKind k in Enum.GetValues(typeof(FindKind))) { var e = FindBook.Get(k); Check(e != null && e.Basic != "" && e.Better.Length >= 1 && e.Clue.Length >= 1 && e.Why != "" && e.WhyNot != "" && SeaItems.Known(e.BestItem), "book entry for " + k); }
    }

    static void Body()
    {
        var b = new SeaBody(); float t = 0; while (!b.Collapsed && t < 3000) { b.Step(0.1f, false, 0, 6, false, false, false); t += 0.1f; } Console.WriteLine($"  eating and drinking nothing at all: down after {t / 60:0.0} min"); Check(t > 300 && t < 700, "starving time " + t);
        b = new SeaBody { Water = 0 }; for (t = 0; t < 120; t += 0.1f) b.Step(0.1f, false, 0, 6, false, false, false); Check(!b.Collapsed, "one empty need alone must not kill");
        var r = new Rng(3); int fended = 0, n = 0; var s = new SharkWatch(); for (t = 0; t < 20000; t += 0.05f) { bool l = s.Mood == SharkMood.Lunge; s.Step(0.05f, 2, 0.55f, l && s.Timer < 0.4f, s.From, false, ref r); if (s.Fended) fended++; if (s.Fended || s.Bit) n++; } Check(fended == n && n > 30, $"good timing always fends: {fended}/{n}");
    }

    static void Book()
    {
        var pairs = new (string makes, string[] uses)[] { ("rain_catcher", new[] { "sailcloth", "barrel" }), ("float", new[] { "barrel", "rope" }), ("shark_lure", new[] { "saltpork", "rope" }), ("glowing_trap", new[] { "lantern", "net" }), ("fire_harpoon", new[] { "harpoon", "rum", "fire" }), ("mast_light", new[] { "chandelier", "rope" }), ("tarred_patch", new[] { "tar", "sailcloth" }), ("blanket_sail", new[] { "blanket", "oar" }), ("stew", new[] { "pot", "fish", "limes" }) };
        foreach (var (makes, uses) in pairs) { foreach (var u in uses) if (u != "fire" && u != "fish") Check(SeaItems.Known(u), "unknown item " + u); foreach (var p in Perms(uses)) Check(Combinations.TryMake(p)?.Makes == makes, string.Join("+", p)); }
        Check(Combinations.TryMake("rope", "rope") == null && Combinations.TryMake("barrel") == null && Combinations.TryMake("barrel", "rope", "tar") == null && Combinations.TryMake() == null && Combinations.TryMake("pot", "pot", "fish") == null, "things that make nothing");
        Check(Combinations.Promising("harpoon", "rum") && !Combinations.Promising("harpoon", "harpoon") && !Combinations.Promising("oar", "tar"), "two of three parts");
        var nb = new Notebook(); int written = 0, changed = 0; nb.Written += _ => written++; nb.Changed += () => changed++;
        Check(nb.Pages.Count == 0, "starts empty"); Check(nb.Made(Combinations.TryMake("rope", "barrel")) && !nb.Made(Combinations.TryMake("barrel", "rope")) && written == 1 && changed == 1 && nb.Pages.Count == 1, "records once"); Check(!nb.Made(null), "nothing is not a recipe");
        nb.Made(Combinations.TryMake("limes", "pot", "fish")); var can = new List<Recipe>(); nb.CanMake(new HashSet<string> { "rope", "barrel", "sailcloth", "pot" }, can); Check(can.Count == 1 && can[0].Makes == "float", "only known and possible recipes: the rain catcher must not show");
        var two = new Notebook(nb.Save()); Check(two.Knows("float") && two.Knows("stew") && two.Pages.Count == 2 && two.Pages[0].Makes == "float", "kept between runs"); Check(new Notebook("rubbish").Pages.Count == 0 && new Notebook("1:float,gone,float,").Pages.Count == 1 && new Notebook("1:").Pages.Count == 0, "a damaged notebook opens");
        // And on a voyage each one does something.
        Voyage V(params string[] haul) => new Voyage(4, haul, new[] { "bell" }); var held = new HashSet<string>();
        var v = V("barrel", "rope", "anchor", "keg"); float before = v.Ride; Check(v.Make("rope", "barrel") != null && v.Ride < before, "float"); v.ToHand(held); Check(held.Contains("rope") && !held.Contains("fire") && !held.Contains("fish"), "to hand");
        v = V("tar", "sailcloth"); Check(v.Make("tar", "sailcloth") == null && v.Has("tar"), "no patch without a crack"); v.Hull.Boards[1] = v.Hull.Boards[5] = BoardState.Cracked; Check(v.Make("sailcloth", "tar") != null && v.Hull.CrackedCount == 0 && !v.Has("tar") && v.Has("sailcloth"), "patch");
        v = V("blanket", "oar"); Check(!v.HasSail && v.Make("blanket", "oar") != null && v.HasSail, "blanket sail"); v = V("pot", "limes"); Check(v.Make("pot", "fish", "limes") == null, "stew needs a fish"); v.Stores.Food = 1; v.Body.Food = 0.1f; Check(v.Make("limes", "fish", "pot") != null && v.Body.Food > 0.9f && v.Stores.Food == 0, "stew");
        v = V("harpoon", "rum"); Check(v.Make("harpoon", "rum", "fire") == null, "no fire, no fire harpoon"); v = V("harpoon", "rum", "flint"); Check(v.Make("harpoon", "rum", "fire") != null && !v.ThrowFire(), "fire harpoon waits for a shark"); v.Shark.Mood = SharkMood.Circling; Check(v.ThrowFire() && !v.ThrowFire(), "one throw");
        v = V("saltpork", "rope"); v.Shark.Mood = SharkMood.Circling; Check(v.Make("rope", "saltpork") != null && v.Stores.Pork == 2 && v.Shark.Mood == SharkMood.Leaving, "lure"); v = V("lantern", "net"); int f0 = v.Stores.Food; v.Make("net", "lantern"); for (float t = 0; t < 130; t += 0.1f) v.Step(0.1f, default); Check(v.Stores.Food > f0, "trap"); v = V("chandelier", "rope"); Check(v.Make("chandelier", "rope") != null && Voyage.Resume(v.Save()).Rigged.Contains("mast_light"), "mast light, kept in the save");
        v = V("sailcloth", "barrel"); Check(v.Make("sailcloth", "barrel") != null, "rain catcher"); v.Stores.Drop("barrel"); Check(!v.Standing("rain_catcher", "sailcloth", "barrel"), "loses a part, stops working");
        // No public way to see what has not been found.
        foreach (var m in typeof(Combinations).GetMembers().Concat(typeof(Notebook).GetMembers())) Check(!m.Name.Contains("All") && !m.Name.Contains("Total") && !m.Name.Contains("Left"), "leaks: " + m.Name);
        Check(typeof(Combinations).GetFields().Length == 0 && typeof(Combinations).GetProperties().Length == 0, "the table can be read from outside");
        IEnumerable<string[]> Perms(string[] a) => a.Length == 2 ? new[] { a, new[] { a[1], a[0] } } : new[] { a, new[] { a[0], a[2], a[1] }, new[] { a[1], a[0], a[2] }, new[] { a[1], a[2], a[0] }, new[] { a[2], a[0], a[1] }, new[] { a[2], a[1], a[0] } };
    }

    static void First()
    {
        var firsts = new List<string>(); int sharkEarly = 0; var order = new Dictionary<string, List<float>>();
        for (int i = 0; i < 20; i++)
        {
            var (h, l) = VoyageTests.Haul(6, i); var f = new FirstDay(); float shown = 0; string cur = null; float since = -99; var log = new List<string>();
            f.Changed += id => { if (id != null) log.Add(id); };
            var r = VoyageTests.Sail((uint)i + 50, Style.Planner, 0.5f, h, l, i, 10, false, v => { f.Step(VoyageTests.Dt, v); if (f.Showing != cur) { cur = f.Showing; since = v.Time; } if (cur != null && v.Time - since > 4) { if (!order.ContainsKey(cur)) order[cur] = new(); order[cur].Add(v.Time); f.Did(cur); shown++; } }, null, () => (f.Done & 2) != 0);
            if (r.FirstShark >= 0 && r.FirstShark < 400) sharkEarly++; Check(log.Count > 0, "nothing taught"); firsts.Add(log[0]);
        }
        Console.WriteLine("  first day, when each control is shown (median s, runs of 20): " + string.Join(", ", order.OrderBy(o => o.Value.OrderBy(q => q).ElementAt(o.Value.Count / 2)).Select(o => $"{o.Key} {o.Value.OrderBy(q => q).ElementAt(o.Value.Count / 2):0} ({o.Value.Count})")));
        Check(sharkEarly == 0, $"shark lunged before 400 s in {sharkEarly} of 20 first days");
        var g = new FirstDay(FirstDay.Lessons.Length == 11 ? (1 << 11) - 1 : 0); Check(g.Showing == null, "taught players see nothing");
    }

    static string Digest(Voyage v) => $"{v.Nav.At.x:R} {v.Nav.At.y:R} {v.Nav.Heading:R} {v.Body.Water:R} {v.Body.Food:R} {v.Stores.Drinks:R} {v.Stores.Meals} {v.Hull.Count} {v.Hull.CrackedCount} {string.Join(",", v.Stores.Items)} {v.Shark.Timer:R} {v.Seen.Count} {v.Guests.Count} {v.Over}";
    static void Saves()
    {
        int longest = 0, tried = 0;
        for (int i = 0; i < 12; i++)
        {
            var (h, l) = VoyageTests.Haul(6, i); string at = null; Voyage from = null; float wake = 0;
            VoyageTests.Sail((uint)i * 31 + 5, i % 2 == 0 ? Style.Bold : Style.Planner, 0.7f, h, l, i, 11 + i * 4, false, v => { if (v.Clock.Hour > 1 && v.Clock.Day > 0 && v.CanSave && v.Time - wake > 500) { wake = v.Time; at = v.Save(); from = v; Again(at, v); } });
        }
        void Again(string text, Voyage v)
        {
            var w = Voyage.Resume(text); longest = Math.Max(longest, text.Length); tried++; Check(w != null, "does not load"); if (w == null) return;
            Check(Digest(w) == Digest(v), $"differs after loading\n   {Digest(v)}\n   {Digest(w)}"); Check(w.Save() == text, "saving again gives something else"); Check(w.Ashore == v.Ashore, $"ashore: {v.Ashore} on {v.Stay?.Find.Id} raft {v.Nav.At} resumed {w.Ashore} {w.IslandHere?.Id} {w.Stay?.Find.Id} island {v.IslandHere?.Id} dist {(v.Stay != null ? Chart2.Dist(v.Stay.Find.At, v.Nav.At) : 0)} of {v.Stay?.Find.Radius}");
        }
        // Two copies of one save go on to live the same life.
        { var (h, l) = VoyageTests.Haul(6, 3); string s = null; VoyageTests.Sail(77, Style.Bold, 0.7f, h, l, 3, 12, false, v => { if (s == null && v.Time > 640 && v.CanSave) s = v.Save(); }); var a = Voyage.Resume(s); var b = Voyage.Resume(s); for (int i = 0; i < 6000; i++) { var hh = new VoyageHands { Raft = new RaftHands { Steer = MathF.Sin(i * 0.01f), Sail = 1 } }; a.Step(0.1f, hh); b.Step(0.1f, hh); } Check(Digest(a) == Digest(b), "two copies part ways"); Check(Voyage.Resume(null) == null && Voyage.Resume("not a save") == null && Voyage.Resume(s.Substring(0, s.Length / 2 / 4 * 4)) == null && Voyage.Resume("") == null, "a damaged save must give null"); }
        Console.WriteLine($"  saves: {tried} dawns saved and loaded alike; longest {longest} letters");
    }

    static void Cargo()
    {
        // Load alone never takes anything off you: a laden raft in fair weather keeps every item for a day.
        var haul = VoyageTests.All.Where(i => i != "bell").Take(30).ToArray(); var v = new Voyage(12, haul, new[] { "bell" }); int lost = 0; v.CargoLost += _ => lost++; int start = v.Stores.Items.Count;
        for (float t = 0; t < 420; t += 0.1f) v.Step(0.1f, new VoyageHands()); Check(start >= 26 && lost == 0, $"overloaded raft lost {lost} of {start} in fair weather"); Console.WriteLine($"  thirty things aboard (ride {v.Ride:0.0}): {lost} lost in seven fair minutes");
        // Tied down, nothing slides in a storm.
        int Slid(bool tie) { int n = 0; for (int s = 0; s < 60; s++) { var w = new Voyage((uint)s, new[] { "rope", "hooks", "flint", "limes" }, new[] { "bell" }); w.CargoLost += _ => n++; for (float t = 0; t < 1800 && !w.Over; t += 0.1f) { w.Body.Water = w.Body.Food = 1; w.Step(0.1f, new VoyageHands { Job = tie && !w.Lashed ? RaftJob.Lash : RaftJob.None }); } } return n; }
        int loose = Slid(false), tied = Slid(true); Console.WriteLine($"  light raft, three days of doing nothing, 60 seeds: {loose} things slid off loose, {tied} when tied down"); Check(tied * 4 < loose, "tying down does not help");
    }
}
