// One captain, moved by the game's own movement: aboard, over the side, onto the beach, round the island, back and off again.
// Seeds, the first of them, then "bigger" for the bigger island, then "walk" for only what is done ashore, "climb" for the steep sides (Climb.cs; "second climb" for those of the second island), or "all" for all there is on an island, by one and by two (Everything.cs).
using System;
using System.Collections.Generic;
using System.Linq;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

static partial class Program
{
    static int _checks, _wrong; static readonly Dictionary<string, List<float>> Took = new Dictionary<string, List<float>>();
    static bool Check(bool ok, string what) { _checks++; if (!ok && ++_wrong <= 40) Console.WriteLine("WRONG " + what); return ok; }
    static void Note(string k, float v) { if (!Took.TryGetValue(k, out var l)) Took[k] = l = new List<float>(); l.Add(v); }

    static CaptainMotor M; static CaptainHands Hands; static Transform T; static readonly float[] Rates = { 1 / 60f, 1 / 144f, 1 / 30f }; static float Dt; static double Row; static int Side; static float Jerk, WasY, WasV; static readonly bool Show = Environment.GetEnvironmentVariable("SHOW") != null; static bool Watch, _fresh, Ashore;
    static LegSea Sea => LegSea.Current; static Transform Boat => Raft.Current.transform;
    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    /// One frame: the world, then the captain.
    static void Frame(Vector3 wish, bool jump = false, float push = 0f, float turn = 0f, bool held = false)
    {
        Sea?.Row(M.OnRaft, push != 0f || turn != 0f, Side, push, turn);
        Engine.Frame(Dt); if (Engine.Errors.Count > 0) { Check(false, Engine.Errors[0]); Engine.Errors.Clear(); }
        M.Tick(new CaptainMotor.Order { Wish = wish, JumpDown = jump, JumpHeld = jump || held, LoadSpeed = Hands.Speed, Burden = Hands.Burden, CanJump = Hands.Burden < 0.9f }, Dt); Hands.Follow(Dt);
        var p = T.position; if (float.IsNaN(p.x + p.y + p.z)) throw new Exception("lost");
        // How suddenly the body that is seen changes height.
        float y = p.y + M.StepLag, v = (y - WasY) / Dt; if (Show && Watch && !_fresh && MathF.Abs(y - WasY - WasV * Dt) > 0.08f) Console.WriteLine($"J {MathF.Abs(y - WasY - WasV * Dt):0.00} g {M.Grounded} raft {M.OnRaft} haul {M.Hauling} lag {M.StepLag:0.00} air {M.AirTime:0.00} v {WasV:0.0}->{v:0.0} pace {Flat(M.Velocity).magnitude:0.0} dt {Dt:0.000}"); if (Watch && !_fresh) Jerk = MathF.Max(Jerk, MathF.Abs(y - WasY - WasV * Dt)); WasY = y; WasV = _fresh ? 0f : v; _fresh = false;
    }
    static bool Until(float seconds, Func<Vector3> wish, Func<bool> done, out float took) { for (took = 0f; took < seconds; took += Dt) { Frame(wish()); if (done()) return true; } return false; }
    static Vector3 Toward(Vector3 to) { var d = Flat(to - T.position); return d.magnitude < 0.05f ? Vector3.zero : d.normalized; }

    static int Main(string[] a)
    {
        bool whole = a.Length > 0 && a[^1] == "all"; if (whole) a = a[..^1];
        bool climb = a.Length > 0 && a[^1] == "climb"; if (climb) a = a[..^1];
        bool enough = a.Length > 0 && a[^1] == "enough"; if (enough) a = a[..^1];
        if (a.Length > 0 && a[^1] == "second") { AtNext = true; a = a[..^1]; }
        if (a.Length > 0 && a[^1] == "walk") { Ashore = true; a = a[..^1]; }
        if (a.Length > 0 && a[^1] == "bigger") { IslandShape.Bigger = true; a = a[..^1]; }
        int seeds = a.Length > 0 ? int.Parse(a[0]) : 6, from = a.Length > 1 ? int.Parse(a[1]) : 0; if (enough) { Enough(seeds, from); Console.WriteLine(_wrong == 0 ? "ALL GOOD" : "PROBLEMS"); return _wrong; }
        Engine.Floor = p => ShipMotion.AtSea ? Ground.At(p.x, p.z, out _) : ShipSolids.OverHull(p) ? ShipSolids.FloorBelow(p.x, p.z, p.y) : -1000f; Captain.Plan = "early"; Captain.Seed = from; Engine.Load(); OpenSea.Enabled = true; OpenSea.Alone = LegMore.WashedUp | LegMore.Cairns | (Environment.GetEnvironmentVariable("CRABS") == "1" ? LegMore.Fire | LegMore.Crabs : 0);
        PlayerPrefs.SetInt((string)typeof(Practice).GetField("SeenKey", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetRawConstantValue(), 1);
        var bot = new GameObject("captain").AddComponent<Captain>(); Ground.Land = new GameObject("land").AddComponent<MeshCollider>();
        var body = new GameObject("walker"); T = body.transform; ShipProbe.Self = T; var cc = body.AddComponent<CharacterController>(); M = new CaptainMotor(cc); Hands = new CaptainHands(cc); var limbs = new GameObject("body").transform; limbs.SetParent(T, false); Hands.Attach(new CaptainStandIn(limbs)); Run.Restarting += () => Hands.Forget();
        Bot = bot; for (int s = from; s < from + seeds; s++) for (int captains = 1; captains <= (whole ? 2 : 1); captains++)
        {
            Dt = Rates[s % Rates.Length]; bot.enabled = true; Captain.Idle = true;
            // The one playing the ship by rote goes down with her now and then: again.
            for (int go = 0; go < 6 && !(Run.State == RunState.Haul && Run.CanSail()); go++) { Run.RequestTitle(); Engine.Frame(Dt); Dice(s * 31 + go); Run.RequestStart(); for (double t = 0; t < 95 && Run.State != RunState.Haul; t += 1 / 60d) Engine.Frame(1 / 60d); }
            if (!Check(Run.State == RunState.Haul && Run.CanSail(), $"{s}: a haul to sail from, {Run.State}")) return 1;
            Dice(s * 31 + 7); Run.RequestSail(); bot.enabled = false; Ground.Boards = Raft.Current.GetComponentInChildren<BoxCollider>(); if (Show) Console.WriteLine($"-- {s} {captains} {Environment.TickCount64 / 1000}"); if (climb) Climb($"seed {s}, {1 / Dt:0} a second", s); else if (whole) Whole($"seed {s}, {1 / Dt:0} a second", captains); else One(s, $"seed {s}, {1 / Dt:0} a second");
            // Off to the menu with something in the arms: nothing of it is left.
            var last = ItemSpawner.Live.FirstOrDefault(i => i != null && i.Number >= 0 && i.gameObject.activeInHierarchy && !i.Aboard && !i.Held); if (last != null) Check(Hands.Take(last), s + ": takes one along"); int before = Hands.Held.Count;
            Run.RequestTitle(); Engine.Frame(Dt); Engine.Frame(Dt); Check(Hands.Held.Count == 0, $"{s}: empty hands at the menu, had {before}"); Check(ItemSpawner.Live.Count == ItemCatalog.Cargo(Fishing.Enabled).Count && ItemSpawner.Live.All(i => i != null && i.gameObject.activeInHierarchy && i.transform.position.magnitude < 40f), $"{s}: the ship has all her things again, {ItemSpawner.Live.Count}"); Check(ItemSpawner.Live.Select(i => i.Number).Distinct().Count() == ItemCatalog.Cargo(Fishing.Enabled).Count, s + ": one of each");
        }
        foreach (var k in Took) { k.Value.Sort(); Console.WriteLine($"{k.Key}: median {k.Value[k.Value.Count / 2]:0.00}, most {k.Value[^1]:0.00}, of {k.Value.Count}"); }
        Console.WriteLine($"shore: {_checks} checks, {_wrong} wrong"); Console.WriteLine(_wrong == 0 ? "ALL GOOD" : "NOT GOOD"); return _wrong == 0 ? 0 : 1;
    }

    /// The run's own dice, so that a seed gives the same ship, haul and island again.
    static void Dice(int seed) => typeof(RunDirector).GetField("_rng", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(RunDirector.Current, new System.Random(seed));

    /// Over the side from anywhere at the edge, crew or no crew in the way.
    static void Leaps(int seed, string at)
    {
        var rng = new System.Random(seed); int stuck = 0; string first = null;
        for (int i = 0; i < 150; i++)
        {
            M.Warp(Boat.TransformPoint(new Vector3((float)rng.NextDouble() * 3f - 1.5f, 0.03f, (float)rng.NextDouble() * 2.4f - 1.2f)), 0f); var way = Boat.rotation * Quaternion.Euler(0f, 90f * rng.Next(4), 0f) * Vector3.forward; string tr = "";
            for (float t = 0; t < 0.4f; t += Dt) Frame(way); bool aboard = M.OnRaft; var b = M.OnBoard; var l = Quaternion.Inverse(Boat.rotation) * way; if (l.x * b.x + l.z * b.z < (MathF.Abs(l.x) > 0.5f ? 1.5f : 1.2f) - 0.4f) continue; // somebody sits in the way
            Frame(way, true);
            for (float t = 0; t < 3f && !M.Swimming; t += Dt) { Frame(way); if (tr.Length < 900) tr += $"{(M.OnRaft ? 'R' : M.Hauling ? 'H' : M.Grounded ? 'G' : 'a')}{M.OnBoard.y:0.00},{M.OnBoard.x:0.0},{M.OnBoard.z:0.0} "; }
            if (!M.Swimming) { stuck++; first ??= $"{b} heading {Quaternion.Inverse(Boat.rotation) * way}, aboard {aboard}: {tr}"; }
        }
        Check(stuck == 0, $"{at}: {stuck} of 150 leaps didn't leave her, such as from {first}");
    }

    static void One(int seed, string at)
    {
        float took; var rng = new System.Random(seed);
        M.Warp(Boat.TransformPoint(new Vector3(0.2f, 0.03f, 0.35f)), 0f); for (int i = 0; i < 20; i++) Frame(Vector3.zero); if (!Ashore) Leaps(seed, at); M.Warp(Boat.TransformPoint(new Vector3(0.2f, 0.03f, 0.35f)), 0f); for (int i = 0; i < 20; i++) Frame(Vector3.zero); Check(M.OnRaft, at + ": standing on the raft");
        // Still on boards that move: the feet go nowhere.
        var spot = M.OnBoard; float slid = 0f; WasY = T.position.y; WasV = 0f; for (float t = 0; t < 6f; t += Dt) { Frame(Vector3.zero, false, 0.9f, 0.2f); slid = MathF.Max(slid, Flat(M.OnBoard - spot).magnitude); } Check(slid < 0.02f, $"{at}: standing still on a moving raft, slid {slid:0.000}");
        // Out there it takes a jump to leave her.
        foreach (float d in new[] { 0f, 90f, 180f, 270f }) { for (float t = 0; t < 1.5f; t += Dt) Frame(Quaternion.Euler(0f, d, 0f) * Vector3.forward); Check(M.OnRaft, $"{at}: walking at the edge at sea goes no further, {d}"); }
        // In, and back again, from any side.
        for (int k = Ashore ? 4 : 0; k < 4; k++)
        {
            var way = Boat.rotation * Quaternion.Euler(0f, k * 90f, 0f) * Vector3.forward; for (float t = 0; t < 0.6f; t += Dt) Frame(way); Frame(way, true); if (!Until(2f, () => way, () => M.Swimming, out took)) { Frame(way, true); Until(3f, () => way, () => M.Swimming, out took); } // from behind somebody it can take two
            Check(M.Swimming, $"{at}: over the side {k}, {M.OnBoard}, on board {M.OnRaft}, crew {string.Join(" ", UnityEngine.Engine.Errors)}{string.Join(" ", Raft.Current.Crew)}"); for (float t = 0; t < 1f; t += Dt) Frame(way);
            if (k == 3) for (float t = 0; t < 4f; t += Dt) Frame(way); // a good way off
            Check(Until(20f, () => Toward(Boat.position), () => M.OnRaft, out took), $"{at}: back aboard from side {k}, {Flat(T.position - Boat.position).magnitude:0.0} m off"); if (k < 3) Note("s from the water onto the raft", took);
        }
        // To the island by paddle, the captain standing aboard.
        var isle = Sea.Plan.World(Sea.Plan.Island.At); Side = 1; float legs = 0f; for (int i = 0; i < 30; i++) Frame(Vector3.zero); Watch = true; Jerk = 0f;
        while (!Sea.State.Aground && legs < 400f) { LegMotion.Aim((Sea.Plan.Island.At - Sea.State.At).normalized, Sea.State.Heading, out float push, out float turn); Frame(Vector3.zero, false, push, turn); legs += Dt; }
        Check(Sea.State.Aground && M.OnRaft, $"{at}: aground after {legs:0} s"); Note("s to the island", legs); Note("jolt afloat, m in a frame", Jerk);
        for (float t = 0; t < 2.5f; t += Dt) Frame(Vector3.zero); var lay = Boat.position; var stood = T.position; for (float t = 0; t < 2f; t += Dt) Frame(Vector3.zero); Check((Boat.position - lay).magnitude < 0.12f, $"{at}: she lies still on the sand, {(Boat.position - lay).magnitude:0.00}");
        // Nowhere on the raft is anyone boxed in by the crew: from everywhere, at most two straight walks lead off it.
        for (float x = Ashore && Environment.GetEnvironmentVariable("BOXED") == null ? 9f : -1.6f; x <= 1.61f; x += 0.4f) for (float z = -1.2f; z <= 1.21f; z += 0.4f)
            {
                bool off = false; int straight = 0; Vector3 Way(int d) => Boat.rotation * new Vector3(MathF.Sin(d * 0.785f), 0f, MathF.Cos(d * 0.785f)); void Stand() { M.Warp(Boat.TransformPoint(new Vector3(x, 0.03f, z)), 0f); _fresh = true; Frame(Vector3.zero); }
                for (int d = 0; d < 8; d++) { Stand(); for (float w = 0f; w < 1.6f && M.OnRaft; w += Dt) Frame(Way(d)); if (!M.OnRaft) { off = true; straight++; } }
                for (int k = 0; k < 64 && !off; k++) { Stand(); for (float w = 0f; w < 0.5f && M.OnRaft; w += Dt) Frame(Way(k / 8)); for (float w = 0f; w < 1.6f && M.OnRaft; w += Dt) Frame(Way(k % 8)); off = !M.OnRaft; }
                if (!off && Show) { string w = ""; for (int d = 0; d < 8; d++) { Stand(); for (float q = 0f; q < 1.6f && M.OnRaft; q += Dt) Frame(Way(d)); w += $"{d}: {M.OnBoard.x:0.00},{M.OnBoard.z:0.00} depth {M.WaterDepth:0.00} ground +0.3 {Ground.At(T.position.x + Way(d).x * 0.3f, T.position.z + Way(d).z * 0.3f, out _) - T.position.y:0.00} +0.6 {Ground.At(T.position.x + Way(d).x * 0.6f, T.position.z + Way(d).z * 0.6f, out _) - T.position.y:0.00}\n"; } Console.WriteLine(w); }
                Check(off, $"{at}: no way off the raft from {x:0.0},{z:0.0}, {By(T.position)}"); Note("ways of 8 that lead straight off the raft", straight);
            }
        M.Warp(Boat.TransformPoint(new Vector3(0.2f, 0.03f, 0.35f)), 0f); _fresh = true; Frame(Vector3.zero);
        // Wherever they kneel to paddle, nobody is sitting there, and it is on the same edge.
        for (float e = Ashore ? 9f : -1.2f; e <= 1.21f; e += 0.1f) foreach (bool flank in new[] { true, false }) foreach (float side in new[] { -1f, 1f })
                {
                    float hx = ShipLayout.RaftSize.x * 0.5f, hz = ShipLayout.RaftSize.y * 0.5f; var k = flank ? new Vector3(side * (hx - 0.33f), 0f, Mathf.Clamp(e, 0.5f - hz, hz - 0.5f)) : new Vector3(Mathf.Clamp(e, 0.5f - hx, hx - 0.5f), 0f, side * (hz - 0.33f));
                    var to = CrewRig.Current.ClearAlong(k, flank ? Vector3.forward : Vector3.right, (flank ? hz : hx) - 0.5f); Check((CrewRig.Current.BesideCrew(to) - to).magnitude < 0.01f && MathF.Abs(flank ? to.x - k.x : to.z - k.z) < 0.01f, $"{at}: room to kneel at {k}, went to {to}"); Note("m along the edge to a free place to kneel", (to - k).magnitude);
                }
        // Straight off over the bow and up the beach.
        Jerk = 0f; Check(Until(5f, () => Toward(isle), () => !M.OnRaft && M.Grounded && !Raft.Current.Contains(T.position, 0.1f), out took), $"{at}: off the raft on foot, {By(T.position)}, on board {M.OnRaft}, {M.OnBoard}, depth {M.WaterDepth:0.0}"); Note("s from the middle of the raft to the sand", took); Note("jolt stepping off", Jerk);
        Jerk = 0f; Check(Until(8f, () => Toward(isle), () => M.WaterDepth < -0.4f && M.Grounded, out took), $"{at}: up out of the water, {M.WaterDepth:0.0}"); Note("s from there to dry sand", took);
        // Round everything there is.
        foreach (var sp in Sea.Plan.Shape.Spots.Where(x => x.Kind != SpotKind.Store).OrderBy(x => rng.Next()))
        {
            var to = Clear(Sea.Island.transform.TransformPoint(sp.At)); var road = Road(T.position, to); if (!Check(road != null, $"{at}: a way to {sp.Kind}, from {By(T.position)} to {By(to)}")) continue; int n = 0; float walked = 0f;
            Check(Until(90f, () => { walked += Dt; while (n < road.Count - 1 && Flat(road[n] - T.position).magnitude < 0.3f) n++; if (Off(road, n) && Road(T.position, to) is { } again) { road = again; n = 0; Note("fell from the way, and found another", 1f); } return Toward(road[n]); }, () => Flat(T.position - to).magnitude < 0.7f, out took), $"{at}: walking to {sp.Kind}, stopped {Flat(T.position - to).magnitude:0.0} m short at height {T.position.y:0.0}, next {(road[n] - T.position)}, {By(T.position)}, on raft {M.OnRaft}, {M.OnBoard}, swimming {M.Swimming}, grounded {M.Grounded}, v {M.Velocity}, ground ahead {string.Join(" ", Enumerable.Range(0, 12).Select(q => (Ground.At(T.position.x + Toward(road[n]).x * q * 0.1f, T.position.z + Toward(road[n]).z * q * 0.1f, out _) - T.position.y).ToString("0.00")))}"); Note("s from one place ashore to the next", took);
            if (Show && Flat(T.position - to).magnitude > 1f) { var isl = Sea.Island.transform; var at0 = isl.InverseTransformPoint(T.position); var pts = road.Select(q => isl.InverseTransformPoint(q)).ToList(); Console.WriteLine($"  round {at0}, north up, 0.5 m a step; o the road, X the captain, # something stands there"); for (float z = 5f; z >= -5f; z -= 0.5f) { string line = ""; for (float x = -5f; x <= 5f; x += 0.5f) { float gx = at0.x + x, gz = at0.z + z; line += $"{Sea.Plan.Shape.Height(gx, gz),5:0.0}" + (x == 0f && z == 0f ? "X" : pts.Any(q => Mathf.Abs(q.x - gx) < 0.25f && Mathf.Abs(q.z - gz) < 0.25f) ? "o" : Ground.Stands(Sea.Plan.Shape, gx, gz, 0f) > -50f ? "#" : " "); } Console.WriteLine(line); } }
        }
        Check(!M.Swimming && MathF.Abs(Ground.Rest(T.position, 0.33f, out _, out _) - 0.33f - T.position.y) < 0.25f, at + ": feet on the ground"); Note("jolt ashore", Jerk);
        if (IslandShape.Bigger) Hut(at);
        if (seed % 2 == 0) { Dig(at, rng); Things(at, rng); } else { Things(at, rng); Dig(at, rng); }
        // Back aboard from the beach, up each side, just by walking at her.
        for (int k = 0; k < 4; k++)
        {
            var side = Quaternion.Euler(0f, k * 90f, 0f) * Vector3.forward; var by = Boat.TransformPoint(new Vector3(side.x * 4.2f, 0f, side.z * 4f)); by.y = MathF.Max(Ground.At(by.x, by.z, out _), Sea.SeaAt(by) - 1f) + 0.1f; M.Warp(by, 0f); _fresh = true; for (float t = 0; t < 0.6f; t += Dt) Frame(Vector3.zero);
            float deep = M.WaterDepth; Jerk = 0f; Check(Board(out took), $"{at}: up from side {k}, standing {deep:0.0} deep, now {M.OnBoard}, swimming {M.Swimming}, grounded {M.Grounded}"); Note("s back aboard from 4 m off", took); Note("jolt going aboard", Jerk);
            for (float t = 0; t < 0.5f; t += Dt) Frame(Vector3.zero); Check(M.OnRaft, $"{at}: and stays there, {k}");
        }
        // Shoulder to her from the shore side, and away.
        Until(4f, () => Toward(isle), () => !M.OnRaft && M.Grounded, out _); for (float t = 0; t < 0.3f; t += Dt) Frame(Toward(isle)); string whence = $"{M.OnBoard} on her {M.OnRaft} hauling {M.Hauling} swimming {M.Swimming}, {By(T.position)}"; Sea.Ask(LegDeed.PushOff); M.ClimbAboard(); Check(Until(3f, () => Vector3.zero, () => M.OnRaft, out took), $"{at}: jumps aboard as she goes, from {whence}, now {M.OnBoard}");
        for (float t = 0; t < 6f; t += Dt) { LegMotion.Aim((Sea.State.At - Sea.Plan.Island.At).normalized, Sea.State.Heading, out float push, out float turn); Frame(Vector3.zero, false, push, turn); } Check(!Sea.State.Aground && M.OnRaft && !Raft.Current.Beached, at + ": afloat again with the captain on her"); Watch = false;
    }

    /// What stands within reach of a place, for whoever has to find out why somebody is stuck there.
    static string By(Vector3 at)
    {
        var s = Sea.Plan.Shape; var l = Sea.Island.transform.InverseTransformPoint(at); string w = $"on the island {l.x:0.0},{l.y:0.0},{l.z:0.0}:"; foreach (var p in s.Props) { float d = Flat(p.At - l).magnitude; if (d < 2.5f || p.Name == "isle_trunk" && d < 5f || p.Name == "isle_oldhut" && d < 4f) if (!p.Name.Contains("bush") && !p.Name.Contains("fern")) w += $" {p.Name} x{p.Scale:0.0} at {p.At.x:0.0},{p.At.z:0.0}"; }
        for (int d = 0; d < 8; d++) { float x = l.x + 0.4f * MathF.Sin(d * 0.785f), z = l.z + 0.4f * MathF.Cos(d * 0.785f); float h = Ground.Stands(s, x, z, 0f); w += $" {s.Height(x, z) - l.y:0.00}{(h > -50f ? "^" : "")}"; } return w;
    }

    /// Fallen from the way: what comes next is out of reach overhead.
    static bool Off(List<Vector3> road, int n) => M.Grounded && Flat(road[n] - T.position).magnitude < 4f && road[n].y - T.position.y > 1.3f + 0.9f * Flat(road[n] - T.position).magnitude;
    static bool Go(Vector3 to, float close, float seconds, out float took)
    {
        took = 0f; var road = Road(T.position, to); if (road == null) return false; int n = 0;
        // The route knows nothing of the raft: leave out what lies on her, where somebody may be sitting.
        bool lap = false; while (n < road.Count - 1 && Raft.Current.Contains(road[n], 0.1f)) { var q = Quaternion.Inverse(Boat.rotation) * (road[n] - Boat.position); q.y = 0f; lap |= (CrewRig.Current.BesideCrew(q) - q).magnitude > 0.2f; n++; }
        if (lap) Note("routes that led through somebody's lap", 1f);
        var was = T.position; float still = 0f, round = 0f, way = 80f; int tries = 0;
        return Until(seconds, () => { while (n < road.Count - 1 && Flat(road[n] - T.position).magnitude < 0.3f) n++; 
            // Somebody sits in the way on the raft: round them, as anyone would.
            if ((round -= Dt) > 0f) return Quaternion.Euler(0f, way, 0f) * Toward(road[n]); still = M.OnRaft && (T.position - was).magnitude < 0.2f * Dt ? still + Dt : 0f; was = T.position; if (still > 0.4f) { still = 0f; tries++; round = 0.5f + 0.3f * (tries % 4); way = (tries % 2 == 0 ? 1f : -1f) * (70f + 37f * (tries % 5)); }
            return Toward(road[n]); }, () => Flat(T.position - to).magnitude < close, out took);
    }

    /// Straight at her, and round a rock that is in the way, as anyone would.
    static bool Board(out float took)
    {
        float round = 0f, held = 0f, side = 1f; var was = T.position; return Until(12f, () => { if ((round -= Dt) > 0f) { was = T.position; return Quaternion.Euler(0f, 80f * side, 0f) * Toward(Boat.position); } held = Flat(T.position - was).magnitude < 1f * Dt ? held + Dt : 0f; was = T.position; if (held > 0.3f) { held = 0f; round = 0.6f; side = -side; Note("steps round a rock beside the raft", 1f); } return Toward(Boat.position); }, () => M.OnRaft, out took);
    }

    /// The nearest place to this one where nothing stands: beside a tree, not in it.
    static Vector3 Clear(Vector3 p)
    {
        var s = Sea.Plan.Shape; var l = Sea.Island.transform.InverseTransformPoint(p); if (Ground.Stands(s, l.x, l.z, 0.7f) < -50f) return p;
        for (float r = 0.2f; r < 3f; r += 0.2f) for (int d = 0; d < 24; d++) { float x = l.x + r * MathF.Sin(d * 0.262f), z = l.z + r * MathF.Cos(d * 0.262f); if (Ground.Stands(s, x, z, 0.7f) < -50f) return Sea.Island.transform.TransformPoint(new Vector3(x, s.Height(x, z), z)); }
        return p;
    }

    /// The old hut: in by the door from outside, everything in it within reach and taken, out again, and one of it carried home.
    static void Hut(string at)
    {
        var s = Sea.Plan.Shape; var foot = s.Spots.First(p => p.Kind == SpotKind.OldHut).At; Vector3 In(float x, float z) => Sea.Island.transform.TransformPoint(foot + new Vector3(x, 0.15f, z)); for (float w = 0; w < 1f; w += Dt) Frame(Vector3.zero);
        var lying = ItemSpawner.Live.Where(i => i != null && i.gameObject.activeInHierarchy && i.Number >= ItemCatalog.All.Count + ItemCatalog.Driftwood && i.Number < ItemCatalog.All.Count + ItemCatalog.Driftwood + ItemCatalog.Old.Length && !i.Aboard && Flat(i.transform.position - In(0, 0)).magnitude < 12f).ToList(); /* another may lie in the old camp */ Check(lying.Count is >= 1 and <= 3, $"{at}: {lying.Count} things in the hut"); float took;
        foreach (var i in lying) Check(Flat(i.transform.position - In(0, 0)).magnitude < 2.6f, $"{at}: {i.Def.Name} lies in the hut");
        Check(Go(In(0, 3.6f), 0.5f, 120f, out took), at + ": to the hut's door"); Check(Until(6f, () => Toward(In(0, 0.6f)), () => Flat(T.position - In(0, 0.6f)).magnitude < 0.3f, out took), $"{at}: straight in at the door, {Flat(T.position - In(0, 0.6f)).magnitude:0.0} m short");
        Check(MathF.Abs(T.position.y - In(0, 0).y) < 0.12f, $"{at}: stands on its floor, {T.position.y - In(0, 0).y:0.00}");
        foreach (var (x, z) in new[] { (-4f, 0f), (0f, -4f), (4f, 0f) }) { M.Warp(In(0, 0.6f), 0f); _fresh = true; for (float w = 0; w < 1.5f; w += Dt) Frame(Toward(In(x, z))); var l = Sea.Island.transform.InverseTransformPoint(T.position) - foot; if (x < 0) Check(l.x > -1.75f, $"{at}: the left wall holds, {l}"); if (z < 0) Check(l.z > -1.5f, $"{at}: the back wall holds, {l}"); if (x > 0) Check(l.x > 2.5f, $"{at}: out where a wall is missing, {l}"); }
        ItemObject home = null; foreach (var i in lying) { M.Warp(In(0, 0.6f), 0f); _fresh = true; Frame(Vector3.zero); if (!Check(Go(i.transform.position, 1.3f, 20f, out took), $"{at}: {i.Def.Name} walked up to, {Flat(T.position - i.transform.position).magnitude:0.0} m off")) continue; Check(Hands.Take(i), $"{at}: {i.Def.Name} taken up"); if (home == null && lying.Count > 1) { Hands.Drop(i, Vector3.zero, false); Frame(Vector3.zero); } home = i; }
        if (home == null) return; Check(Go(Beside(), 0.8f, 150f, out took), at + ": out of the hut and home"); Board(out took); if (Hands.Held.Contains(home.Def)) Hands.Drop(home, Vector3.zero, M.OnRaft); for (float w = 0; w < 0.6f; w += Dt) Frame(Vector3.zero); Check(home.Aboard && Sea.Leg.Voyage.Has(home.Def.Id), $"{at}: {home.Def.Name} from the hut stowed, and it counts as the real thing");
        M.Warp(Boat.TransformPoint(new Vector3(0.2f, 0.03f, 0.35f)), 0f); _fresh = true; Frame(Vector3.zero);
    }

    /// The cairns: a wrong one first, left half dug and gone back to, then the right one, and what is in its chest carried to the raft.
    static void Dig(string at, System.Random rng)
    {
        float t = 0f, took; for (; t < 10f && !Sea.Plan.Cairns.Ready; t += Dt) Frame(Vector3.zero); for (float w = 0f; w < 1.5f; w += Dt) Frame(Vector3.zero);
        var c = Sea.Plan.Cairns; if (!Check(c.Ready, at + ": the cairns are worked out")) return; var digs = Sea.GetComponentsInChildren<LegThing>(true).Where(x => x.Goes).ToList(); Check(digs.Count == 12, $"{at}: {digs.Count} places to dig"); int chest = Sea.Leg.Voyage.InChest, live = ItemSpawner.Live.Count, food = Sea.State.Meals;
        Check(chest >= 0 && !ItemSpawner.Live.Any(i => i != null && i.Number == chest && i.gameObject.activeInHierarchy), $"{at}: what's in the chest, {chest}, isn't lying about already");
        int other = (c.Right + 1 + rng.Next(11)) % 12; foreach (var (n, whole) in new[] { (other, false), (other, true), (c.Right, true) })
        {
            var p = Sea.Island.transform.TransformPoint(c.Cairns[n].At); if (!Check(Go(p, 1.1f, 90f, out took), $"{at}: cairn {n} walked to")) return; var dig = digs[n]; Check(Flat(dig.PromptPoint - p).magnitude < 0.05f, $"{at}: the prompt is at the cairn"); int was = Sea.State.Cairns[n]; float dug = 0f;
            while (dug < (whole ? 6f : 1.5f) && Sea.State.Cairns[n] < LegState.Dug) { dig.Work(); Frame(Vector3.zero); dug += Dt; }
            if (!whole) { for (float w = 0f; w < 1f; w += Dt) Frame(Vector3.zero); Check(Sea.State.Cairns[n] is > 25 and < 45 || Bot.Held.Any(d => d.Id == "shovel"), $"{at}: half dug stays half dug, {Sea.State.Cairns[n]}"); continue; }
            Check(Sea.State.Cairns[n] == LegState.Dug && dug < (was > 0 ? 3.4f : 4.8f), $"{at}: dug in {dug:0.0} s"); if (n != c.Right) Check(!ItemSpawner.Live.Any(i => i != null && i.Number == chest && i.gameObject.activeInHierarchy) && Sea.State.Meals == food, at + ": only sand under the wrong one"); Note("s of digging", dug);
        }
        for (float w = 0f; w < 0.5f; w += Dt) Frame(Vector3.zero); var found = ItemSpawner.Live.FirstOrDefault(i => i != null && i.Number == chest && i.gameObject.activeInHierarchy); if (!Check(found != null, at + ": the chest has something in it")) return;
        Check(Flat(found.transform.position - Sea.Island.transform.TransformPoint(c.Cairns[c.Right].At)).magnitude < 0.5f, $"{at}: it lies in the chest"); Check(Sea.Leg.Shore.Washed.All(a => a.Number != chest), at + ": and nowhere else");
        if (!Check(Hands.Take(found), at + ": taken out")) return; Go(Beside(), 0.8f, 120f, out took); Board(out took); Hands.Drop(found, Vector3.zero, M.OnRaft); for (float w = 0; w < 0.6f; w += Dt) Frame(Vector3.zero); Check(found.Aboard && Sea.Leg.Voyage.Has(found.Def.Id), $"{at}: {found.Def.Id} from the chest stowed");
        M.Warp(Boat.TransformPoint(new Vector3(0.2f, 0.03f, 0.35f)), 0f); _fresh = true; Frame(Vector3.zero);
    }

    /// What washed up from the ship: fetched with the captain's own hands, and stowed on the raft.
    static void Things(string at, System.Random rng)
    {
        var lying = ItemSpawner.Live.Where(i => i != null && i.gameObject.activeInHierarchy && i.Number >= 0 && !i.Aboard && Sea.Leg.Shore.Washed.Any(a => a.Number == i.Number)).ToList(); Check(lying.Count == Sea.Leg.Shore.Washed.Count && lying.Count >= 3, $"{at}: {lying.Count} things lie about"); float t = 0f; int k = 0;
        foreach (var i in lying) Check(!i.Held && i.Body.IsSleeping() | i.Body.linearVelocity.magnitude < 0.2f, $"{at}: {i.Def.Id} lies still, {i.Body.linearVelocity.magnitude:0.0}");
        foreach (var i in lying.OrderBy(x => rng.Next()))
        {
            string it = $"{at}: {i.Def.Id}"; if (!Check(Go(i.transform.position, 1.2f, 90f, out float took), $"{it} walked to, from {Sea.Island.transform.InverseTransformPoint(T.position)} to {Sea.Island.transform.InverseTransformPoint(i.transform.position)}, {took:0} s, swimming {M.Swimming}, by the raft {Boat.InverseTransformPoint(T.position)}, on it {M.OnRaft}, heading for {string.Join(" ", (Road(T.position, i.transform.position) ?? new List<Vector3>()).Take(4).Select(q => Boat.InverseTransformPoint(q)))}")) continue; t += took; float ride = Sea.State.Ride; int cargo = Raft.Current.Cargo.Count;
            if (k == lying.Count - 1) break; // one stays, for the way home
            if (!Check(Hands.Take(i) && Hands.Held.Contains(i.Def), it + " taken up")) continue;
            if (k++ == 1)
            {
                // Dropped far out: it comes back to the sand by itself, where it can be fetched.
                Hands.Drop(i, Vector3.zero, false); var off = (Sea.State.At - Sea.Plan.Island.At).normalized; if (rng.Next(4) > 0) off = off * 0.3f + new Vector2(off.y, -off.x) * (rng.Next(2) * 2 - 1); var out_ = Sea.Plan.World(Sea.Plan.Island.At + off.normalized * 70f); /* mostly round a corner from the raft */ out_.y = 0.3f; i.transform.position = out_; i.Body.position = out_; float swim = 0f; while (swim < 130f && !i.Aboard && Sea.Island.transform.InverseTransformPoint(i.transform.position) is var q && !(Sea.AtHand(i.transform.position) && q.y > 0.1f)) { Frame(Vector3.zero); swim += Dt; }
                Check(i != null && i.gameObject.activeInHierarchy && ItemSpawner.Live.Contains(i) && swim < 130f, $"{it} comes ashore again after {swim:0} s, {By(i.transform.position)}, by the raft {Boat.InverseTransformPoint(i.transform.position)}, wet since {i.WetSince:0} of {Time.time:0}, dry {Sea.Dry(i.transform.position)}, {i.Body.linearVelocity}"); Note("s for the sea to bring a thing back", swim);
                if (i.Aboard) { Note("brought by the sea right onto the raft", 1f); continue; }
                if (!Check(Go(i.transform.position, 1.2f, 120f, out took) && Hands.Take(i), $"{it} fetched from there, {Flat(T.position - i.transform.position).magnitude:0.0} m from it, {By(i.transform.position)}, by the raft {Boat.InverseTransformPoint(i.transform.position)}")) continue;
            }
            var home = Boat.position + Flat(T.position - Boat.position).normalized * 0.01f; Go(Beside(), 0.8f, 120f, out took); t += took; Check(Board(out took), $"{it} carried aboard, {Flat(T.position - Boat.position).magnitude:0.0} m off, swimming {M.Swimming}");
            Hands.Drop(i, Vector3.zero, M.OnRaft); for (float w = 0; w < 0.6f; w += Dt) Frame(Vector3.zero); Check(i.Aboard && Raft.Current.Cargo.Count == cargo + 1 && Sea.Leg.Voyage.Has(i.Def.Id), it + " stowed, and the voyage knows"); if (i.Def.Load > 0 && Raft.Current.Cargo.Count(d => d.Id == i.Def.Id) == 1) Check(Sea.State.Ride > ride, $"{it} weighs on her, {ride:0.00} to {Sea.State.Ride:0.00}, {string.Join(" ", Raft.Current.Cargo.Select(d => d.Id))}");
        }
        // And off again, as the crabs will have it.
        var some = lying.FirstOrDefault(i => i.Aboard); if (some != null) { int cargo = Raft.Current.Cargo.Count; Raft.Current.GiveUp(some); Frame(Vector3.zero); Check(!some.Aboard && some.Held && Raft.Current.Cargo.Count == cargo - 1, at + ": given up"); var b = Beside(); var l = Sea.Island.transform.InverseTransformPoint(b); var to = Sea.Leg.Shore.BeachBy(new Vector2(l.x, l.z), new Vector2(l.x, l.z)); var put = Sea.Island.transform.TransformPoint(new Vector3(to.x, Sea.Plan.Shape.Height(to.x, to.y) + 0.1f, to.y)); Raft.LetLoose(some, put, Quaternion.identity); for (float w = 0; w < 2f; w += Dt) Frame(Vector3.zero); Check(!some.Held && Flat(some.transform.position - put).magnitude < 1f, at + ": and lies loose elsewhere"); Check(!some.Aboard && Sea.Leg.Voyage.Has(some.Def.Id) == Raft.Current.Cargo.Any(d => d.Id == some.Def.Id) && Raft.Current.Cargo.Count == cargo - 1, at + ": off the raft and out of the voyage"); }
        Note("s of walking for all of them, one at a time", t);
        M.Warp(Boat.TransformPoint(new Vector3(0.2f, 0.03f, 0.35f)), 0f); _fresh = true; Frame(Vector3.zero);
    }
    /// Dry ground close to the raft.
    static Vector3 Beside() { var isle = Sea.Plan.World(Sea.Plan.Island.At); var d = Flat(isle - Boat.position).normalized; for (float f = 1.5f; f < 9f; f += 0.3f) { var p = Boat.position + d * f; var l = Sea.Island.transform.InverseTransformPoint(p); if (Ground.At(p.x, p.z, out var c) > 0.15f && c == Ground.Land && Ground.Stands(Sea.Plan.Shape, l.x, l.z, 0.7f) < -50f) { p.y = Ground.At(p.x, p.z, out _); return p; } } return Boat.position; }

    // What leads where, once it has been worked out for this island.
    static IslandShape _ways; static readonly Dictionary<((int, int), (int, int)), float> Ways = new();

    /// Where there is no easy way, one that has to be climbed, if the body can.
    static List<Vector3> Road(Vector3 a, Vector3 b)
    {
        a = Clear(a); /* down from a rock beside the raft */ var l = Road(a, b, 0.7f); if (l != null || !IslandShape.Bigger) return l; Ways.Clear(); l = Road(a, b, 1.3f); Ways.Clear(); if (l != null) { Note("ways with something to climb", 1f); Console.WriteLine($"  a climb to {By(b)}"); } return l;
    }

    /// A way a person would go: over ground no steeper than about forty degrees, and not through deep water.
    static List<Vector3> Road(Vector3 a, Vector3 b, float most)
    {
        const float G = 0.3f; b = Clear(b); var isle = Sea.Island.transform; var la = isle.InverseTransformPoint(a); var lb = isle.InverseTransformPoint(b); (int, int) Cell(Vector3 p) => ((int)MathF.Round(p.x / G), (int)MathF.Round(p.z / G)); float H((int x, int z) c) => Sea.Plan.Shape.Height(c.x * G, c.z * G);
        // Nor over a bank between two easy places, for somebody as wide as a captain.
        bool Steep((int x, int z) c, (int x, int z) n) { float ax = c.x * G, az = c.z * G, dx = (n.x - c.x) * G / 4f, dz = (n.z - c.z) * G / 4f, d = MathF.Sqrt(dx * dx + dz * dz); for (int side = -1; side <= 1; side++) for (int i = 0; i < 4; i++) { float x = ax + dx * i - dz / d * side * 0.33f, z = az + dz * i + dx / d * side * 0.33f; if (MathF.Abs(Sea.Plan.Shape.Height(x + dx, z + dz) - Sea.Plan.Shape.Height(x, z)) > d * 1.1f) return true; } return false; }
        var start = Cell(la); var end = Cell(lb); var cost = new Dictionary<(int, int), float> { [start] = 0f }; var back = new Dictionary<(int, int), (int, int)>(); var open = new PriorityQueue<(int x, int z), float>(); open.Enqueue(start, 0f);
        while (open.TryDequeue(out var c, out _))
        {
            if (c == end) { var l = new List<Vector3> { b }; for (var q = c; q != start; q = back[q]) l.Add(isle.TransformPoint(new Vector3(q.x * G, H(q), q.z * G))); l.Reverse(); return l; }
            for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
                {
                    if (dx == 0 && dz == 0) continue; var n = (c.x + dx, c.z + dz); float d = G * MathF.Sqrt(dx * dx + dz * dz); if (_ways != Sea.Plan.Shape) { _ways = Sea.Plan.Shape; Ways.Clear(); }
                    if (!Ways.TryGetValue((c, n), out float up)) { float h = H(n); up = MathF.Abs(h - H(c)) / d; if (h < -1f || up > most || Ground.Stands(Sea.Plan.Shape, n.Item1 * G, n.Item2 * G, 0.45f) > -50f || most < 1f && Steep(c, n)) up = -1f; Ways[(c, n)] = up; } if (up < 0f) continue;
                    float w = cost[c] + d * (1f + up); if (cost.TryGetValue(n, out float had) && had <= w) continue; cost[n] = w; back[n] = c; open.Enqueue(n, w + G * MathF.Sqrt((n.Item1 - end.Item1) * (n.Item1 - end.Item1) + (n.Item2 - end.Item2) * (n.Item2 - end.Item2)));
                }
        }
        return null;
    }
}
