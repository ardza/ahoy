using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ahoy.AtSea;
using UnityEngine;

/// The bigger first island: whether all of it can be walked, landed on and seen from the hill, and how long a first visit may take.
static class WildTests
{
    const float Run = 5.5f;                       // CaptainMotor.RunSpeed; it is the same uphill
    const float Lowest = -0.5f, Steepest = 0.62f; // as LegShore walks

    static float wettest;
    static int checks, wrong; static readonly Dictionary<string, int> bad = new();
    static void Is(bool ok, string what, string at) { checks++; if (ok) return; wrong++; bad.TryGetValue(what, out int n); bad[what] = n + 1; if (n < 3) Console.WriteLine($"  WRONG {what}: {at}"); }

    /// The ground as somebody on foot meets it, a metre at a time.
    public sealed class Land
    {
        public readonly IslandShape S; public readonly int Half, Wide; public readonly float[] H; public readonly bool[] On; public readonly float[] G;
        public Land(IslandShape s)
        {
            S = s; Half = Mathf.CeilToInt(s.LandRadius + 8); Wide = Half * 2 + 1; H = new float[Wide * Wide]; G = new float[H.Length];
            for (int z = -Half; z <= Half; z++) for (int x = -Half; x <= Half; x++) { H[At(x, z)] = s.Height(x, z); }
            foreach (var o in s.Props)
            {
                float t = IslandShape.Boulder(o.Name, out float thick, out _) ? (thick + 0.05f) * o.Scale : o.Name.StartsWith("isle_palm") ? 0.3f * o.Scale : IslandShape.Post(o); if (t <= 0) continue; t += 0.45f;
                for (int z = Mathf.CeilToInt(o.At.z - t); z <= o.At.z + t; z++) for (int x = Mathf.CeilToInt(o.At.x - t); x <= o.At.x + t; x++) if (Mathf.Abs(x) <= Half && Mathf.Abs(z) <= Half && (x - o.At.x) * (x - o.At.x) + (z - o.At.z) * (z - o.At.z) < t * t) H[At(x, z)] = float.NaN;
            }
            for (int z = -Half; z <= Half; z++) for (int x = -Half; x <= Half; x++) if (s.Blocks(x, z, 0.4f)) H[At(x, z)] = float.NaN;
            On = Reach(Near(new Vector2(s.Landing.x, s.Landing.y + 3)));
        }
        public int At(int x, int z) => (z + Half) * Wide + x + Half;
        public Vector2 Of(int i) => new Vector2(i % Wide - Half, i / Wide - Half);
        public int Near(Vector2 p) { int best = -1; float d = 99; for (int z = -2; z <= 2; z++) for (int x = -2; x <= 2; x++) { int i = Mathf.RoundToInt(p.x) + x, k = Mathf.RoundToInt(p.y) + z; if (Mathf.Abs(i) > Half || Mathf.Abs(k) > Half || !(H[At(i, k)] > Lowest) || On != null && !On[At(i, k)]) continue; float e = Chart2.Dist(new Vector2(i, k), p); if (e < d) { d = e; best = At(i, k); } } return best; }
        public bool Step(int c, int dx, int dz, out int to)
        {
            int cx = c % Wide - Half, cz = c / Wide - Half, x = cx + dx, z = cz + dz; to = -1; if (Mathf.Abs(x) > Half || Mathf.Abs(z) > Half) return false; to = At(x, z);
            float d = dx != 0 && dz != 0 ? 1.414f : 1f; if (!(H[to] > Lowest) || !(Mathf.Abs(H[to] - H[c]) <= Steepest * d)) return false;
            float mid = S.Height(cx + dx * 0.5f, cz + dz * 0.5f); return Mathf.Abs(mid - H[c]) <= 0.45f * d && Mathf.Abs(H[to] - mid) <= 0.45f * d;
        }
        bool[] Reach(int from) { var on = new bool[H.Length]; if (from < 0) return on; var q = new Queue<int>(); on[from] = true; q.Enqueue(from); while (q.Count > 0) { int c = q.Dequeue(); for (int k = 0; k < 9; k++) if (k != 4 && Step(c, k % 3 - 1, k / 3 - 1, out int t) && !on[t]) { on[t] = true; q.Enqueue(t); } } return on; }

        /// Where somebody can fall or slide to from ground one walks on, and never walk out of again: down is always possible, up only as far as one steps.
        public List<int> Traps()
        {
            bool Goes(int c, int k, out int t) { int cx = c % Wide - Half, cz = c / Wide - Half, x = cx + k % 3 - 1, z = cz + k / 3 - 1; t = -1; if (Mathf.Abs(x) > Half || Mathf.Abs(z) > Half) return false; t = At(x, z); if (float.IsNaN(H[t]) || float.IsNaN(H[c])) return false; float d = (k & 1) == 0 ? 1.414f : 1f, mid = S.Height((cx + x) * 0.5f, (cz + z) * 0.5f); return H[t] - H[c] <= 1.15f * d && mid - H[c] <= 0.6f * d && H[t] - mid <= 0.6f * d; } // 49 degrees: the captain walks up 56
            var fell = (bool[])On.Clone(); var q = new Queue<int>(); var into = new List<int>[H.Length]; for (int c = 0; c < H.Length; c++) if (On[c]) q.Enqueue(c);
            while (q.Count > 0) { int c = q.Dequeue(); for (int k = 0; k < 9; k++) if (k != 4 && Goes(c, k, out int t)) { (into[t] ??= new()).Add(c); if (!fell[t]) { fell[t] = true; q.Enqueue(t); } } }
            var out_ = new bool[H.Length]; for (int c = 0; c < H.Length; c++) if (On[c] || H[c] < 0f) { out_[c] = true; q.Enqueue(c); } while (q.Count > 0) { int c = q.Dequeue(); if (into[c] != null) foreach (int b in into[c]) if (!out_[b]) { out_[b] = true; q.Enqueue(b); } }
            var l = new List<int>(); for (int c = 0; c < H.Length; c++) if (fell[c] && !out_[c]) l.Add(c); return l;
        }

        int[][] links;
        /// Which cells lead where. Worked out once, for the walkers.
        void Link() { if (links != null) return; links = new int[H.Length][]; for (int c = 0; c < H.Length; c++) { if (!On[c]) continue; var l = new List<int>(); for (int k = 0; k < 9; k++) if (k != 4 && Step(c, k % 3 - 1, k / 3 - 1, out int t)) l.Add(t); links[c] = l.ToArray(); } }

        /// Metres on foot from here to everywhere; wading and thickets are shunned a little, as people do. from gives the way back.
        public float[] Walks(int start, out int[] from, Func<int, float> shun = null)
        {
            Link(); var far = new float[H.Length]; from = new int[H.Length]; Array.Fill(far, float.MaxValue); Array.Fill(from, -1); var q = new PriorityQueue<int, float>(); far[start] = 0; q.Enqueue(start, 0);
            while (q.TryDequeue(out int c, out float d)) { if (d > far[c]) continue; foreach (int t in links[c]) { float n = d + (Math.Abs(t - c) == 1 || Math.Abs(t - c) == Wide ? 1f : 1.414f) * (shun != null ? shun(t) : 1f); if (n < far[t]) { far[t] = n; from[t] = c; q.Enqueue(t, n); } } }
            return far;
        }
    }

    public static readonly SpotKind[] Now = { SpotKind.Spring, SpotKind.Fruit, SpotKind.Wood, SpotKind.Store, SpotKind.RopePost, SpotKind.View, SpotKind.Beacon, SpotKind.Rock, SpotKind.Coconut };

    public static bool Check(int seeds)
    {
        checks = wrong = 0; bad.Clear(); var quarter = new List<float>(); var layout = new List<double>(); var loot = new List<int>(); int rums = 0; float narrow = 99, tilt = 99, longest = 0; wettest = 0;
        // ONLY=72,146: just these. PART=1/3: every third, from the second.
        var only = Environment.GetEnvironmentVariable("ONLY")?.Split(',').Select(uint.Parse).ToHashSet(); var part = (Environment.GetEnvironmentVariable("PART") ?? "0/1").Split('/').Select(uint.Parse).ToArray();
        for (uint k = 0; k < seeds; k++)
        {
            if (only != null ? !only.Contains(k) : k % part[1] != part[0]) continue; string at = "island " + k; var sw = System.Diagnostics.Stopwatch.StartNew(); var s = new IslandShape(IslandKind.Wild, 5000 + k * 131); if (k > 5) layout.Add(sw.Elapsed.TotalMilliseconds);
            var land = new Land(s);
            foreach (var p in s.Spots)
            {
                bool wet = p.Kind == SpotKind.Landing || p.Kind == SpotKind.Pools || p.Kind == SpotKind.Oysters || p.Kind == SpotKind.Crabbing || p.Kind == SpotKind.Trunk || p.Kind == SpotKind.Curtain; int n = -1; float near = 99; var c = new Vector2(p.At.x, p.At.z);
                for (int i = 0; i < land.On.Length; i++) if (land.On[i]) { float d = Chart2.Dist(land.Of(i), c); if (d < near) { near = d; n = i; } }
                Is(near < (p.Kind == SpotKind.Coconut ? 1.9f : p.Kind == SpotKind.Curtain ? 2.9f : p.Kind == SpotKind.Store || p.Kind == SpotKind.OldTree ? 2.2f : p.Kind == SpotKind.Trunk || p.Kind == SpotKind.Oysters || p.Kind == SpotKind.Pools ? 2.2f : 1.5f), p.Kind + " can be walked to", at + $", {near:0.0} m short");
                if (!wet && p.Kind != SpotKind.Store) Is(s.Slope(p.At.x, p.At.z) < (p.Kind == SpotKind.Beacon || p.Kind == SpotKind.View ? 20 : 17), p.Kind + " stands level", at + $", {s.Slope(p.At.x, p.At.z):0} degrees at {p.At.x:0},{p.At.z:0}");
            }
            foreach (var p in s.Paths) for (int i = 0; i < p.P.Length; i += 3) { bool ok = land.Near(new Vector2(p.P[i].x, p.P[i].z)) >= 0; Is(ok || s.Height(p.P[i].x, p.P[i].z) < 0.3f, "every path is open", at + $" at {p.P[i].x:0},{p.P[i].z:0}"); }
            // Level ground kept for building, and for the big rock.
            void Even(SpotKind kind, float half, float most) { foreach (var p in s.Spots.Where(x => x.Kind == kind)) { float lo = 99, hi = -99; for (float x = -half; x <= half; x += 0.5f) for (float z = -half; z <= half; z += 0.5f) { float h = s.Height(p.At.x + x, p.At.z + z); lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); } Is(hi - lo < most, kind + " ground is even", at + $", {hi - lo:0.00} m"); } }
            Even(SpotKind.Rock, 3.5f, 0.3f); Even(SpotKind.Camp, 2.5f, 0.3f); Even(SpotKind.OldHut, 2.2f, 0.3f); Even(SpotKind.Slip, 2.5f, 0.3f);
            var slip = s.Spots.First(x => x.Kind == SpotKind.Slip).At; float prev = s.Height(slip.x, slip.z), worst = 0; bool sea = false; for (float d = 0.5f; d < 14; d += 0.5f) { float h = s.Height(slip.x, slip.z - d); worst = MathF.Max(worst, MathF.Abs(h - prev) / 0.5f); prev = h; if (h < -0.6f) { sea = true; break; } } Is(sea && worst < 0.5f, "a raft can be run down to the sea", at + $", steepest {worst:0.00}"); Is(slip.y > 0.75f, "it stands above the tide", at + $" {slip.y:0.00}");
            // Down onto the meadow, all of it.
            var eye = s.Spots.First(x => x.Kind == SpotKind.View).At + Vector3.up * 1.6f; var m = s.MeadowAt; int blind = 0, all = 0; float steep = 0, sum = 0; int sloping = 0;
            for (float x = -10; x <= 10; x += 2) for (float z = -6; z <= 6; z += 2)
                {
                    float gx = m.x + x, gz = m.y + z, gy = s.Height(gx, gz) + 0.12f, l = MathF.Sqrt((gx - eye.x) * (gx - eye.x) + (gz - eye.z) * (gz - eye.z)); all++; tilt = MathF.Min(tilt, MathF.Atan2(eye.y - gy, l) * Mathf.Rad2Deg); sum += s.Slope(gx, gz); if (s.Slope(gx, gz) > 15) sloping++;
                    for (float f = 1; f < l; f += 0.7f) if (s.Height(eye.x + (gx - eye.x) * f / l, eye.z + (gz - eye.z) * f / l) > eye.y + (gy - eye.y) * f / l) { blind++; break; }
                }
            Is(blind <= all / 40, "the hilltop looks down on the whole meadow", at + $", {blind} of {all} hidden"); Is(sloping <= all / 7, "the meadow is mostly flat", at + $", {sloping} of {all} steep"); steep = sum / all; longest = MathF.Max(longest, Chart2.Dist(new Vector2(eye.x, eye.z), m));
            // The cove and the landing don't see each other.
            var cove = s.Areas.First(a => a.Name == "Cove").At; Is(Hidden(s, s.Landing + new Vector2(0, -14), cove, 1.9f), "the cove can't be seen from the landing", at);
            // From every side: a raft that comes straight in touches somewhere one can walk off into the island.
            var ok4 = new int[4]; for (int a = 0; a < 360; a += 5) { var d = Chart2.Dir(a); for (float r = s.Extent; r > 10; r -= 0.5f) { var p = d * r; if (s.Height(p.x, p.y) < -0.15f) continue; bool dry = false; for (float q = 1; q < 5 && !dry; q += 1) { int i = land.Near(d * (r - q)); dry = i >= 0 && land.H[i] > 0.4f; } if (dry) ok4[(a + 45) / 90 % 4]++; break; } }
            for (int i = 0; i < 4; i++) { Is(ok4[i] >= 2, "two landings from every side", at + $", side {i}: {ok4[i]}"); quarter.Add(ok4[i] / 18f); }
            // The hut: in by the door, room to stand, not seen from where they land, and every find within reach of somebody inside.
            var hut = s.Spots.First(x => x.Kind == SpotKind.OldHut).At; bool Free(float x, float z) => !s.Blocks(hut.x + x, hut.z + z, 0.38f); bool door = true; for (float z = 3f; z >= -0.2f; z -= 0.1f) door &= Free(0, z); Is(door, "one can walk in at the door", at); Is(!Free(-1.9f, 0) && !Free(0, -1.7f), "its walls stand", at);
            foreach (var f in IslandShape.HutFinds) { bool near = false; for (float x = -1.4f; x <= 1.4f; x += 0.2f) for (float z = -1f; z <= 1.2f; z += 0.2f) near |= Free(x, z) && MathF.Sqrt((x - f.x) * (x - f.x) + (z - f.z) * (z - f.z)) < 1.2f; Is(near, "what lies in it can be reached", at); }
            Is(HiddenTop(s, s.Landing + new Vector2(0, -14), new Vector2(hut.x, hut.z), 2.9f), "the hut can't be seen from the landing", at);
            var dice = new System.Random((int)k); var had = Ahoy.ItemCatalog.All.Select(d => d.Id).OrderBy(_ => dice.Next()).Take(dice.Next(0, 20)).ToList(); var found = HutFinds.Pick(s, 900 + k, had); loot.Add(found.Count); foreach (var f in found) { var id = Ahoy.ItemCatalog.Numbered(f.Number).Id; if (id == "rum") rums++; Is(id != "rum" || !had.Contains("rum"), "never a second jug of rum", at); Is(id is not ("hardtack" or "limes" or "saltpork" or "water"), "no food in the hut", at); }
            Is(found.Count >= 1 && found.Select(f => f.Number).Distinct().Count() == found.Count && found.Select(f => f.At).Distinct().Count() == found.Count, "something lies in the hut, each in its own place", at); Is(HutFinds.Pick(s, 900 + k, had).Select(f => f.Number).SequenceEqual(found.Select(f => f.Number)), "the same again from the same seed", at);
            Cuts(s, land, at);
            var held = land.Traps(); Is(held.Count == 0, "a place one falls into and can't walk out of", at + $": {held.Count} m2, " + string.Join(" ", held.Take(6).Select(c => $"{land.Of(c).x:0},{land.Of(c).y:0}")));
            // Water at the landing beach, and all the way up.
            float drink = 99; for (int i = 0; i < land.On.Length; i++) if (land.On[i]) { var q = land.Of(i); if (Chart2.Dist(q, s.Landing) > 34) continue; var wa = s.WaterBy(q.x, q.y); if (Chart2.Dist(q, new Vector2(wa.x, wa.z)) < 1.5f) drink = MathF.Min(drink, Chart2.Dist(q, s.Landing)); } Is(drink < 34, "fresh water near the landing", at + $" {drink:0}"); wettest = drink < 99 ? MathF.Max(wettest, drink) : wettest;
            // The stream always runs down, and is nowhere deeper than a knee.
            var st = s.Stream.P; for (int i = 1; i < st.Length; i++) Is(st[i].y < st[i - 1].y + 1e-4f, "the stream runs down", at); Is(st[^1].y < 0.35f, "the stream reaches the sea", at + $" {st[^1].y:0.00}");
            // What stops one lies nowhere on a path.
            foreach (var p in s.Props) if (p.Name.StartsWith("isle_boulder") || p.Name == "isle_palm" || p.Name == "isle_palm_bent" || IslandShape.JungleTree(p.Name) || p.Name == "isle_old_tree") Is(s.OnPath(p.At.x, p.At.z, out _) < 0.5f, "nothing stands on a path", at + " " + p.Name);
            Is(s.Props.Count(p => p.Name == "isle_fruit_bush") == s.Spots.Count(p => p.Kind == SpotKind.Fruit), "one bush to each fruit spot", at);
        }
        foreach (var b in bad.OrderByDescending(b => b.Value)) Console.WriteLine($"  {b.Value,5} x {b.Key}");
        Console.WriteLine($"growth: at least {shortest:0} m round where it is {(IslandShape.Overgrown ? "shut" : "open")}, saves {worthLeast:0} m at least; furthest from the raft on foot: {homeMost:0} m, {homeMost / Run:0} s ({homeFrom})");
        Console.WriteLine($"wild: {seeds} islands, {checks} checks, {wrong} wrong; shore one can land on {quarter.Average() * 100:0}% (least on a side {quarter.Min() * 100:0}%), hill to far meadow at least {tilt:0} degrees down, fresh water at most {wettest:0} m from the landing, in the hut {loot.Average():0.0} things ({loot.Count(n => n == 1)} times only one, rum {rums} times), laid out in {layout.OrderBy(x => x).ElementAt(layout.Count / 2):0.0} ms"); return wrong == 0;
    }

    static float shortest = 99, worthLeast = 999, blockedMost, homeMost; static string homeFrom = "";

    /// Growth across a gap shuts it, wall to wall; once it is cut the way through is short; and without a blade there is a longer way round to either side and to every hidden place.
    static void Cuts(IslandShape s, Land shut, string at)
    {
        int home = shut.Near(new Vector2(s.Landing.x, s.Landing.y + 3)); var far = shut.Walks(home, out _);
        for (int i = 0; i < far.Length; i++) if (far[i] < 1e6f && far[i] > homeMost) { homeMost = far[i]; homeFrom = $"{at} {shut.Of(i)}"; }
        foreach (var h in s.Hidden()) { int c = shut.Near(new Vector2(h.x, h.z)); Is(c >= 0 && far[c] < 1e6f, "a hidden place can be reached without a blade", at + $" {h.x:0},{h.z:0}"); }
        if (Environment.GetEnvironmentVariable("GROUND") is string gs) { var v = gs.Split(',').Select(float.Parse).ToArray(); float mir = s.Spots.First(p => p.Kind == SpotKind.Spring).At.x < 0 ? 1 : -1; Console.WriteLine(at); for (float z = v[1] + 10; z >= v[1] - 10; z -= 1) { string line = $"{z,5:0} "; for (float x = v[0] - 12; x <= v[0] + 12; x += 1) { int c = shut.Near(new Vector2(x * mir, z)); bool on = c >= 0 && Chart2.Dist(shut.Of(c), new Vector2(x * mir, z)) < 0.8f && far[c] < 1e6f; line += $"{s.Height(x * mir, z),5:0.0}" + (float.IsNaN(shut.H[shut.At(Mathf.RoundToInt(x * mir), Mathf.RoundToInt(z))]) ? "X" : on ? "." : "#"); } Console.WriteLine(line); } }
        if (!IslandShape.Overgrown) return; IslandShape.Overgrown = false; var open = new IslandShape(IslandKind.Wild, s.Seed); IslandShape.Overgrown = true; var free = new Land(open);
        for (int i = 0; i < s.Spots.Count; i++)
        {
            if (s.Spots[i].Kind != SpotKind.Curtain) continue; var c = s.Spots[i].At; var way = Chart2.Dir(s.Through(i)); var across = new Vector2(way.y, -way.x); string where = at + $" growth {c.x:0},{c.z:0}";
            Vector2 a = new Vector2(c.x, c.z) - way * 2.5f, b = new Vector2(c.x, c.z) + way * 2.5f; int ca = shut.Near(a), cb = shut.Near(b); Is(ca >= 0 && cb >= 0, "both sides of the growth are open ground", where); if (ca < 0 || cb < 0) continue;
            float round = shut.Walks(ca, out _)[cb]; int fa = free.Near(shut.Of(ca)), fb = free.Near(shut.Of(cb)); float through = fa < 0 || fb < 0 ? 1e6f : free.Walks(fa, out _)[fb]; Is(through < 12f, "once cut one walks straight through", where + $" {through:0} m"); Is(round > 14f, "the growth shuts the gap", where + $", round it in {round:0} m"); Is(round < 1e6f, "there is a way round the growth", where);
            shortest = MathF.Min(shortest, round); worthLeast = MathF.Min(worthLeast, round - through);
            // The wall it hangs in: beside it one stands on nothing one could walk up.
            foreach (int side in new[] { -1, 1 }) { var e = new Vector2(c.x, c.z) + across * (side * (IslandShape.GrowthHalf.x + 0.45f)); float up = s.Height(e.x, e.y) - c.y; blockedMost = MathF.Max(blockedMost, 1.2f - up); Is(up > 0.6f, "rock on either side of the growth", where + $" side {side}: {up:0.0} m"); }
        }
    }

    static bool HiddenTop(IslandShape s, Vector2 a, Vector2 b, float top)
    {
        float ha = 2.2f, hb = s.Height(b.x, b.y) + top; int n = Mathf.CeilToInt(Chart2.Dist(a, b)); for (int i = 1; i < n - 3; i++) { float t = i / (float)n; if (s.Height(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t) > ha + (hb - ha) * t) return true; }
        return false;
    }

    static bool Hidden(IslandShape s, Vector2 a, Vector2 b, float up)
    {
        float ha = MathF.Max(0, s.Height(a.x, a.y)) + up, hb = s.Height(b.x, b.y) + 1.6f; int n = Mathf.CeilToInt(Chart2.Dist(a, b)); for (int i = 1; i < n; i++) { float t = i / (float)n; if (s.Height(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t) > ha + (hb - ha) * t) return true; }
        return false;
    }

    // ------------------------------------------------------------ a first visit

    /// Something to notice. Stop: seconds they stand there the first time. Doing it properly later isn't counted.
    public struct Sight { public string Name; public Vector2 At; public float Stop, Far; public bool Only; }

    /// What there is now or soon on this ground; what is only kept for living here later isn't in it.
    public static List<Sight> Sights(IslandShape s, uint seed)
    {
        var l = new List<Sight>(); void Add(string n, Vector3 p, float stop, float far) => l.Add(new Sight { Name = n, At = new Vector2(p.x, p.z), Stop = stop, Far = far, Only = stop == 0 });
        foreach (var p in s.Spots) switch (p.Kind)
            {
                case SpotKind.Spring: Add("spring", p.At, 5, 12); break; case SpotKind.Fruit: Add("fruit", p.At, 5, 11); break; case SpotKind.Wood: Add("driftwood", p.At, 2, 20); break;
                case SpotKind.Store: Add("store", p.At + new Vector3(0, 0, -3), 8, 18); break; case SpotKind.RopePost: Add("rope post", p.At, 5, 14); break; case SpotKind.View: Add("view from the top", p.At, 12, 8); break;
                case SpotKind.Beacon: Add("ring of stones", p.At, 3, 14); break; case SpotKind.Rock: Add("big rock", p.At + new Vector3(-2.6f * MathF.Sign(p.At.x), 0, 0), 8, 25); break; case SpotKind.Coconut: Add("coconuts", p.At, 5, 20); break;
                case SpotKind.OldHut: Add("old hut", p.At + new Vector3(0, 0, 0.4f), 12, 20); break; case SpotKind.OldTree: Add("old tree", p.At, 0, 26); break; case SpotKind.Oysters: Add("oysters", p.At, 0, 12); break;
                // Not to be used yet, only noticed in passing: they need their models.
                case SpotKind.Trunk: Add("fallen trunk", p.At, 0, 13); break; case SpotKind.Pools: Add("tide pools", p.At, 0, 16); break; case SpotKind.Stone: Add("stones", p.At, 0, 9); break; case SpotKind.Crabbing: Add("crab", p.At, 0, 8); break; case SpotKind.Camp: Add("clearing", p.At, 0, 10); break; case SpotKind.Curtain: Add("growth to cut", p.At, 0, 14); break;
            }
        foreach (var o in s.Props) if (o.Name == "isle_wreck_ribs") Add("wreck", o.At, 6, 28); else if (o.Name == "prop_crate") Add("old camp", o.At, 5, 12); else if (o.Name == "isle_old_tree" && !s.Spots.Any(p => p.Kind == SpotKind.OldTree && Chart2.Dist(new Vector2(p.At.x, p.At.z), new Vector2(o.At.x, o.At.z)) < 2)) Add("giant tree", o.At, 0, 22);
        foreach (var h in s.Hidden().Skip(1).Take(2)) Add("hidden find", h, 5, 8);
        var m = s.MeadowAt; Add("cairns", new Vector3(m.x, 0, m.y), 12, 22); foreach (var a in s.Areas) if (a.Name == "Point" || a.Name == "Cove" || a.Name == "Knoll" || a.Name == "West beach") Add(a.Name.ToLower(), new Vector3(a.At.x, 0, a.At.y), 6, 14);
        var st = s.Stream.P[s.Stream.P.Length * 4 / 10]; Add("stream", st, 0, 10);
        // The mouth of it, shining on the sand.
        var mouth = new Vector2(s.Landing.x, s.Landing.y + 3); var fresh = s.WaterBy(mouth.x, mouth.y); Add("fresh water", fresh, 5, 30);
        // Eight things from the ship: near the landing, on the beach, on the hill, and two tucked away.
        var r = new Rng(seed * 77 + 5); var land = new Land(s); string[] kind = { "near", "hill", "beach", "tucked", "hill", "beach", "beach", "tucked" };
        foreach (var w in kind) for (int go = 0; go < 4000; go++)
            {
                int i = r.Range(0, land.On.Length); if (!land.On[i]) continue; var p = land.Of(i); float h = land.H[i], off = Chart2.Dist(p, s.Landing); if (h < 0.7f || s.Slope(p.x, p.y) > 13 || w == "near" && (off < 7 || off > 16) || w == "beach" && (h > 1.7f || off < 26) || w == "hill" && h < 5f || w == "tucked" && (off < 40 || s.Growth(p.x, p.y) < 0.5f)) continue;
                if (l.Any(o => Chart2.Dist(o.At, p) < 8)) continue; l.Add(new Sight { Name = "from the ship", At = p, Stop = 5, Far = w == "tucked" ? 6 : 13 }); break;
            }
        return l;
    }

    public sealed class Visit { public float Most9, Time9, Fetch, Time, Walked, Stood, LongestDull, Dull15; public int Found, Of; public List<Vector2> Track = new(); public List<(float t, string what, Vector2 at)> Log = new(); }

    /// <summary>
    /// Somebody who has never been here. They know only what they have seen: go to what catches the eye, nearest first; otherwise where they
    /// haven't looked yet, along a path rather than through a thicket. Ground and growth hide things. They run three quarters of the time at
    /// most (pace), because they look about. It ends when everything is found or most seconds are up.
    /// </summary>
    public static Visit First(IslandShape s, uint seed, float pace, float most, int people = 1)
    {
        var land = new Land(s); var sights = Sights(s, seed); int n = land.H.Length; var v = new Visit { Of = sights.Count(x => !x.Only) }; var g = new float[n]; var path = new bool[n]; for (int i = 0; i < n; i++) if (land.On[i]) { var p = land.Of(i); g[i] = s.Growth(p.x, p.y); path[i] = s.OnPath(p.x, p.y, out _) > 0.6f; }
        var known = new bool[n]; var spotted = new bool[sights.Count]; var done = new bool[sights.Count]; var taken = new int[people]; Array.Fill(taken, -1);
        float Shun(int i) => 1f + 1.2f * g[i] + (path[i] ? 0f : 0.35f) + (land.H[i] < 0.2f ? 0.8f : 0f);
        bool Sees(Vector2 a, Vector2 b, float far)
        {
            float d = Chart2.Dist(a, b); if (d > far) return false; if (d < 2f) return true; float ha = s.Height(a.x, a.y) + 1.7f, hb = s.Height(b.x, b.y) + 0.5f, thick = 0; int m = Mathf.CeilToInt(d);
            for (int i = 1; i < m; i++) { float t = i / (float)m; var p = a + (b - a) * t; int c = land.At(Mathf.Clamp(Mathf.RoundToInt(p.x), -land.Half, land.Half), Mathf.Clamp(Mathf.RoundToInt(p.y), -land.Half, land.Half)); float h = land.H[c]; if (h > ha + (hb - ha) * t) return false; if (h + 1.6f > ha + (hb - ha) * t) thick += g[c]; if (thick > 4.5f) return false; }
            return true;
        }
        var at = new int[people]; var busy = new float[people]; var way = new List<int>[people]; for (int w = 0; w < people; w++) { at[w] = land.Near(new Vector2(s.Landing.x + w, s.Landing.y + 3)); way[w] = new List<int>(); }
        void Look(int w)
        {
            var me = land.Of(at[w]); float sight = 13f;
            for (int z = -13; z <= 13; z++) for (int x = -13; x <= 13; x++) { int i = (int)me.x + x, k = (int)me.y + z; if (Mathf.Abs(i) > land.Half || Mathf.Abs(k) > land.Half || x * x + z * z > sight * sight) continue; int c = land.At(i, k); if (land.On[c] && !known[c] && Sees(me, new Vector2(i, k), sight)) known[c] = true; }
            for (int k = 0; k < sights.Count; k++) if (!spotted[k] && Sees(me, sights[k].At, sights[k].Far)) { spotted[k] = true; if (sights[k].Only) done[k] = true; v.Log.Add((v.Time, "sees " + sights[k].Name, sights[k].At)); }
        }
        for (int w = 0; w < people; w++) Look(w); float dull = 0; int had = spotted.Count(x => x); const float dt = 0.25f; var owed = new float[people];
        while (v.Time < most && done.Any(d => !d))
        {
            v.Time += dt; dull += dt; bool any = false;
            for (int w = 0; w < people; w++)
            {
                if (busy[w] > 0) { busy[w] -= dt; if (w == 0) v.Stood += dt; any = true; continue; }
                if (taken[w] >= 0 && Chart2.Dist(land.Of(at[w]), sights[taken[w]].At) < 2.3f) { done[taken[w]] = true; busy[w] = sights[taken[w]].Stop; v.Found++; v.Log.Add((v.Time, sights[taken[w]].Name, sights[taken[w]].At)); taken[w] = -1; way[w].Clear(); any = true; continue; }
                if (way[w].Count == 0)
                {
                    var far = land.Walks(at[w], out var from, Shun); int goal = -1; float best = float.MaxValue; taken[w] = -1;
                    for (int k = 0; k < sights.Count; k++) if (spotted[k] && !done[k] && !taken.Contains(k)) { int c = land.Near(sights[k].At); if (c >= 0 && far[c] < best) { best = far[c]; goal = c; taken[w] = k; } }
                    // What lies far behind waits while there is something new close by.
                    float fresh = float.MaxValue; int next = -1; for (int c = 0; c < n; c++) if (land.On[c] && !known[c] && far[c] < 1e6f) { float cost = far[c] + (path[c] ? 0f : 9f); for (int o = 0; o < people; o++) if (o != w) cost += MathF.Max(0, 25f - Chart2.Dist(land.Of(at[o]), land.Of(c))) ; if (cost < fresh) { fresh = cost; next = c; } }
                    if (goal < 0 || fresh < best - 18f) { goal = next; taken[w] = -1; }
                    if (goal < 0) continue; for (int c = goal; c != at[w]; c = from[c]) way[w].Add(c); way[w].Reverse(); if (way[w].Count == 0) { known[goal] = true; continue; }
                }
                any = true; owed[w] += Run * pace * dt; bool news = false;
                while (way[w].Count > 0) { int c = way[w][0]; float d = Chart2.Dist(land.Of(at[w]), land.Of(c)); if (owed[w] < d) break; owed[w] -= d; at[w] = c; way[w].RemoveAt(0); if (w == 0) v.Walked += d; bool was = taken[w] < 0 && way[w].Count > 0 && known[way[w][^1]]; int b4 = spotted.Count(x => x); Look(w); news |= spotted.Count(x => x) > b4 || taken[w] < 0 && way[w].Count > 0 && known[way[w][^1]] && !was; if (w == 0) v.Track.Add(land.Of(c)); }
                if (news && taken[w] < 0) way[w].Clear();
            }
            int now = spotted.Count(x => x) + v.Found; if (now > had || busy[0] > 0) { had = now; v.LongestDull = MathF.Max(v.LongestDull, dull); if (v.Found <= v.Of * 0.9f) { v.Most9 = MathF.Max(v.Most9, dull); v.Time9 = v.Time; } if (dull > 15) { v.Dull15 += dull; v.Log.Add((v.Time, $"dull {dull:0}", land.Of(at[0]))); } dull = 0; }
            if (!any) break;
        }
        // What bringing the ship's things to the raft would add: there and back again for each, at a run.
        var home = land.Walks(land.Near(new Vector2(s.Landing.x, s.Landing.y + 3)), out _, Shun); foreach (var o in sights) if (o.Name == "from the ship") { int c = land.Near(o.At); if (c >= 0) v.Fetch += 2f * home[c] / Run; }
        return v;
    }

    public static void Times(int seeds)
    {
        foreach (var (name, people, pace) in new[] { ("together, looking about (pace 0.75)", 1, 0.75f), ("together, never slowing (pace 1)", 1, 1f), ("split up, looking about", 2, 0.75f) })
        {
            var all = new List<Visit>(); for (uint k = 0; k < seeds; k++) { var s = new IslandShape(IslandKind.Wild, 5000 + k * 131); all.Add(First(s, k, pace, 1200, people)); }
            if (people == 1 && pace < 1) foreach (var q in all.Take(4)) Console.WriteLine("  " + string.Join(", ", q.Log.Where(l => !l.what.StartsWith("sees")).Select(l => $"{l.t:0}:{l.what}({l.at.x:0},{l.at.y:0})")));
            if (people == 1 && pace < 1) { var where = new List<string>(); for (int i = 0; i < all.Count; i++) { int side = new IslandShape(IslandKind.Wild, 5000 + (uint)i * 131).Mirror ? -1 : 1; for (int j = 0; j < all[i].Log.Count; j++) if (all[i].Log[j].what.StartsWith("dull") && float.Parse(all[i].Log[j].what[5..]) > 22) { var e = all[i].Log[j]; var next = all[i].Log.Skip(j + 1).FirstOrDefault(q => !q.what.StartsWith("dull")); var b4 = all[i].Log.Take(j).LastOrDefault(q => !q.what.StartsWith("sees") && !q.what.StartsWith("dull")); where.Add($"{e.what[5..]}s@{e.t:0}/{all[i].Time:0} {b4.what}->{next.what}"); } } Console.WriteLine("  long gaps: " + string.Join("; ", where)); }
            var s0 = new IslandShape(IslandKind.Wild, 5000);
            float Q(Func<Visit, float> f, float q) { var l = all.Select(f).OrderBy(x => x).ToList(); return l[(int)((l.Count - 1) * q)]; }
            Console.WriteLine($"{name}: {Q(v => v.Time, 0.1f) / 60:0.0} / {Q(v => v.Time, 0.5f) / 60:0.0} / {Q(v => v.Time, 0.9f) / 60:0.0} min (tenth, half, nine tenths), of it standing {Q(v => v.Stood, 0.5f) / 60:0.0}; on foot {Q(v => v.Walked, 0.5f):0} m; found {all.Average(v => v.Found):0.0} of {all.Average(v => v.Of):0.0}; longest with nothing new: median {Q(v => v.LongestDull, 0.5f):0} s, nine tenths {Q(v => v.LongestDull, 0.9f):0} s; time in gaps over 15 s {Q(v => v.Dull15, 0.5f):0} s; up to nine in ten things found: {Q(v => v.Time9, 0.5f) / 60:0.0} min, longest gap median {Q(v => v.Most9, 0.5f):0} s, nine tenths {Q(v => v.Most9, 0.9f):0} s; fetching the ship's things {Q(v => v.Fetch, 0.5f):0} s more; plants: {s0.Props.Count(p => p.Name.Contains("palm"))} palms, {s0.Props.Count(p => p.Name.Contains("fern") || p.Name.EndsWith("_bush"))} bushes and ferns, {s0.Props.Count(p => p.Name.Contains("boulder"))} boulders");
        }
    }

    // Triangles of the models, read from the files. Those still to be made: what was asked for.
    static readonly Dictionary<string, int> Tri = new() { ["isle_palm"] = 1370, ["isle_palm_bent"] = 1398, ["isle_jungle_tree"] = 1902, ["isle_jungle_tree_b"] = 1542, ["isle_jungle_tree_c"] = 1904, ["isle_broadleaf"] = 316, ["isle_boulder"] = 450, ["isle_boulder_b"] = 450, ["isle_boulder_c"] = 500, ["isle_bush"] = 414, ["isle_fern"] = 288, ["isle_bigleaf"] = 192, ["isle_tallgrass"] = 36, ["isle_tallgrass_b"] = 36, ["isle_tallgrass_c"] = 36 };
    const int Low = 300;                          // what the lighter trees were ordered at

    static readonly List<GreensPlan.Call> drawn = new();
    static int Cost(GreensPlan.Call d, bool lows) => (d.Light && lows && GreensPlan.Kinds[d.Kind].Low != null ? Low : Tri[GreensPlan.Kinds[d.Kind].Model]) * d.Count;
    /// The calls hold just what each patch by itself would be shown as: none left out, none twice, none lighter or darker.
    static bool Same(GreensPlan g, Vector3 eye, Vector4[] sides)
    {
        var got = new int[g.Patches.Count]; foreach (var d in drawn) { int n = 0; for (int i = d.First; i < d.First + d.Patches; i++) { int k = g.Which[i]; if (g.Patches[k].Kind != d.Kind || got[k] != 0) return false; got[k] = (d.Shade ? 2 : 1) + (d.Light ? 2 : 0); n += g.Patches[k].Count; } if (n != d.Count || n > GreensPlan.Most) return false; }
        for (int k = 0; k < got.Length; k++) { int v = GreensPlan.Shows(g.Patches[k], eye, sides); if (got[k] != (v == 0 ? 0 : v + (GreensPlan.Off(g.Patches[k], eye) > GreensPlan.LowAt ? 2 : 0))) return false; }
        return true;
    }

    /// What a picture costs, from every stretch of path and from the hilltop, all round: as counted, not measured on a graphics card.
    public static void Greens(int seeds)
    {
        var calls = new List<int>(); var shade = new List<int>(); var tris = new List<int>(); var before = new List<int>(); var beforeTris = new List<int>(); var plants = new List<int>(); double worst = 0; int bad = 0; float tall = MathF.Tan(30 * Mathf.Deg2Rad) * 1.06f; var sides = new Vector4[4];
        for (uint k = 0; k < seeds; k++)
        {
            var s = new IslandShape(IslandKind.Wild, 5000 + k * 131); var g = new GreensPlan(s); plants.Add(g.All.Count); if (g.Patches.Sum(p => p.Count) != g.All.Count || g.All.Count != s.Props.Count(p => GreensPlan.KindOf(p.Name) >= 0) + s.TallGrass().Count) bad++;
            foreach (var path in s.Paths) for (int i = 0; i < path.P.Length; i += 6) for (int a = 0; a < 360; a += 45)
                    {
                        var f = new Vector3(MathF.Sin(a * Mathf.Deg2Rad), -0.12f, MathF.Cos(a * Mathf.Deg2Rad)); f /= f.magnitude; var right = new Vector3(f.z, 0, -f.x); right /= right.magnitude; var up = new Vector3(f.y * right.z - f.z * right.y, f.z * right.x - f.x * right.z, f.x * right.y - f.y * right.x);
                        var q = path.P[i]; var eye = new Vector3(q.x, s.Height(q.x, q.z) + 2.2f, q.z) - f * 3.5f; GreensPlan.Sides(eye, f, up, right, tall, tall * 16 / 9f, sides); int c = 0, h = 0, t = 0, b = 0, bt = 0; var w = System.Diagnostics.Stopwatch.StartNew();
                        g.Picture(eye, sides, drawn); worst = Math.Max(worst, w.Elapsed.TotalMilliseconds); foreach (var d in drawn) { c++; if (d.Shade) h++; t += Cost(d, true); } if (!Same(g, eye, sides)) bad++;
                        foreach (var o in g.All) { float x = o.At.x - eye.x, y = o.At.y + 1 - eye.y, z = o.At.z - eye.z; bool seen = true; foreach (var d in sides) seen &= d.x * o.At.x + d.y * (o.At.y + 1) + d.z * o.At.z + d.w > -2f; if (seen) { b++; bt += Tri[o.Name]; } }
                        calls.Add(c); shade.Add(h); tris.Add(t); before.Add(b); beforeTris.Add(bt);
                    }
        }
        int Q(List<int> l, float q) { var o = l.OrderBy(x => x).ToList(); return o[(int)((o.Count - 1) * q)]; }
        Two(seeds, true); Two(seeds, false);
        Console.WriteLine($"greens: {plants.Average():0} plants, tufts and boulders, {bad} plans or pictures with some missing; {calls.Count} pictures. Calls: middle {Q(calls, 0.5f)}, most {Q(calls, 1)}; into the shadows, for each ring of them: {Q(shade, 0.5f)}, most {Q(shade, 1)}; triangles: middle {Q(tris, 0.5f)}, most {Q(tris, 1)}. One object each without patches or distance: middle {Q(before, 0.5f)}, most {Q(before, 1)} objects, {Q(beforeTris, 0.5f)} / {Q(beforeTris, 1)} triangles.");
    }

    /// The same from the shore and from where it grows thickest, and how far one sees there.
    static void Two(int seeds, bool lows)
    {
        float tall = MathF.Tan(30 * Mathf.Deg2Rad) * 1.06f; var sides = new Vector4[4]; var line = "";
        foreach (string from in new[] { "shore", "thickest" })
        {
            var calls = new List<int>(); var tris = new List<int>(); var sees = new List<float>();
            for (uint k = 0; k < seeds; k++)
            {
                var s = new IslandShape(IslandKind.Wild, 5000 + k * 131); var g = new GreensPlan(s); var spots = new List<Vector2>();
                if (from == "shore") for (int a = 0; a < 360; a += 15) { var d = Chart2.Dir(a); float r = 110; while (r > 5 && s.Height(d.x * r, d.y * r) < 0.7f) r -= 0.5f; spots.Add(d * r); }
                else { var big = g.All.Where(p => p.Name.StartsWith("isle_jungle_tree") || p.Name == "isle_broadleaf" || p.Name.StartsWith("isle_palm")).ToList(); spots = s.Paths.SelectMany(p => p.P).Select(q => new Vector2(q.x, q.z)).OrderByDescending(q => big.Count(o => Chart2.Dist(new Vector2(o.At.x, o.At.z), q) < 10)).Take(12).ToList(); }
                foreach (var q in spots)
                {
                    float head = s.Height(q.x, q.y) + 1.6f;
                    for (int a = 0; a < 360; a += 45)
                    {
                        var f = new Vector3(MathF.Sin(a * Mathf.Deg2Rad), -0.12f, MathF.Cos(a * Mathf.Deg2Rad)); f /= f.magnitude; var right = new Vector3(f.z, 0, -f.x); right /= right.magnitude; var up = new Vector3(f.y * right.z - f.z * right.y, f.z * right.x - f.x * right.z, f.x * right.y - f.y * right.x);
                        var eye = new Vector3(q.x, head + 0.6f, q.y) - f * 3.5f; GreensPlan.Sides(eye, f, up, right, tall, tall * 16 / 9f, sides); int c = 0, t = 0;
                        g.Picture(eye, sides, drawn); foreach (var d in drawn) { c++; t += Cost(d, lows); } calls.Add(c); tris.Add(t);
                    }
                    if (from == "thickest") for (int a = 0; a < 360; a += 10)
                    {
                        var d = Chart2.Dir(a); float reach = 60; for (float r = 0.5f; r < 60; r += 0.5f) if (s.Height(q.x + d.x * r, q.y + d.y * r) > head) { reach = r; break; }
                        foreach (var o in g.All) { float half = o.Name == "isle_broadleaf" ? 0.9f * o.Scale : o.Name.StartsWith("isle_jungle_tree") || o.Name.StartsWith("isle_palm") ? 0.3f * o.Scale : o.Name == "isle_bush" ? 0.7f * o.Scale : 0; if (half == 0) continue; float x = o.At.x - q.x, z = o.At.z - q.y, on = x * d.x + z * d.y; if (on < 0.5f || on > reach || MathF.Abs(x * d.y - z * d.x) > half) continue; float high = o.Name == "isle_broadleaf" ? 2.2f : o.Name == "isle_bush" ? 1.2f : 6; if (o.At.y + high * o.Scale > head) reach = on; }
                        sees.Add(reach);
                    }
                }
            }
            int Q(List<int> l, float q) => l.OrderBy(x => x).ToList()[(int)((l.Count - 1) * q)]; line += $"from the {from}: calls {Q(calls, 0.5f)}, most {Q(calls, 1)}; triangles {Q(tris, 0.5f)}, most {Q(tris, 1)}. ";
            if (sees.Count > 0) { sees.Sort(); line += $"There one sees {sees[sees.Count / 2]:0} m, in a tenth of the directions more than {sees[sees.Count * 9 / 10]:0} m. "; }
        }
        Console.WriteLine((lows ? "" : "WITHOUT the light trees ") + line);
    }

    /// Square metres above the still sea.
    public static float Dry(IslandShape s) { int n = 0; float r = s.LandRadius + 8; for (float z = -r; z <= r; z += 0.5f) for (float x = -r; x <= r; x += 0.5f) if (s.Height(x, z) > 0f) n++; return n * 0.25f; }

    /// Everything tools/sea/wild.py draws, for one island.
    public static void Export(string dir, uint seed)
    {
        Directory.CreateDirectory(dir); var s = new IslandShape(IslandKind.Wild, seed); const int px = 1300; const float across = 190f; // 130 until the island was made twice as big
        var rgb = new byte[px * px * 3];
        for (int y = 0; y < px; y++) for (int x = 0; x < px; x++)
            {
                float wx = (x + 0.5f) / px * across - across / 2, wz = across / 2 - (y + 0.5f) / px * across; float h = s.Height(wx, wz); var nn = s.Normal(wx, wz, 0.5f); var c = s.Paint(wx, wz, h, nn.y, out _); float lit = h > 0 ? 0.6f + 0.55f * Mathf.Clamp01(nn.x * -0.55f + nn.y * 0.55f + nn.z * 0.55f) : 1;
                float d = s.FromStream(wx, wz, out float bed); if (h > 0.02f && h < bed + IslandShape.StreamFull && d < 2.2f) { c = new Color(0.25f, 0.62f, 0.66f); lit = 1; }
                float t = h > 0 ? 1 : Mathf.Clamp01(1 + h / 6f) * 0.8f; var sea = new Color(0.06f, 0.37f, 0.42f); int i = (y * px + x) * 3; rgb[i] = (byte)(255 * Mathf.Clamp01(sea.r + (c.r * lit - sea.r) * t)); rgb[i + 1] = (byte)(255 * Mathf.Clamp01(sea.g + (c.g * lit - sea.g) * t)); rgb[i + 2] = (byte)(255 * Mathf.Clamp01(sea.b + (c.b * lit - sea.b) * t));
            }
        File.WriteAllBytes(Path.Combine(dir, "wild.rgb"), rgb); using var w = new StreamWriter(Path.Combine(dir, "wild.txt")); w.WriteLine($"size {px} {across} {s.Top} {(s.Mirror ? -1 : 1)}");
        foreach (var p in s.Props) w.WriteLine($"prop {p.Name} {p.At.x:0.00} {p.At.z:0.00} {p.Scale:0.00}"); foreach (var p in s.Spots) w.WriteLine($"spot {p.Kind} {p.At.x:0.00} {p.At.z:0.00} {p.At.y:0.0}");
        foreach (var p in s.Paths) w.WriteLine("path " + string.Join(" ", p.P.Select(q => $"{q.x:0.0} {q.z:0.0}"))); foreach (var a in s.Areas) w.WriteLine($"area {a.At.x} {a.At.y} {a.R} {a.Name}");
        w.WriteLine($"meadow {s.MeadowAt.x} {s.MeadowAt.y} {IslandShape.MeadowHalf.x} {IslandShape.MeadowHalf.y}");
        w.WriteLine($"ground {Dry(s):0}"); var land = new Land(s); foreach (var a in s.Areas) { int c = land.Near(a.At); if (c < 0) for (int r = 1; r < 6 && c < 0; r++) for (int k = 0; k < 8 && c < 0; k++) c = land.Near(a.At + Chart2.Dir(k * 45) * r); if (c < 0) continue; var far = land.Walks(c, out _); foreach (var b in s.Areas) { int e = land.Near(b.At); if (e >= 0 && string.CompareOrdinal(a.Name, b.Name) < 0) w.WriteLine($"walk {far[e]:0} {far[e] / Run:0.0} {a.Name} | {b.Name}"); } }
        var v = First(s, seed, 0.75f, 1200); w.WriteLine("track " + string.Join(" ", v.Track.Select(q => $"{q.x} {q.y}"))); foreach (var l in v.Log.Where(l => !l.what.StartsWith("sees") && !l.what.StartsWith("dull"))) w.WriteLine($"log {l.t:0} {l.at.x:0.0} {l.at.y:0.0} {l.what}"); w.WriteLine($"visit {v.Time:0} {v.Walked:0} {v.Stood:0} {v.Found} {v.Of} {v.LongestDull:0}");
    }
}
