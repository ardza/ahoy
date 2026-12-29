// One captain, moved by the game's own movement: aboard, over the side, onto the beach, round the island, back and off again.
using System;
using System.Collections.Generic;
using System.Linq;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

static class Program
{
    static int _checks, _wrong; static readonly Dictionary<string, List<float>> Took = new Dictionary<string, List<float>>();
    static bool Check(bool ok, string what) { _checks++; if (!ok && ++_wrong <= 40) Console.WriteLine("WRONG " + what); return ok; }
    static void Note(string k, float v) { if (!Took.TryGetValue(k, out var l)) Took[k] = l = new List<float>(); l.Add(v); }

    static CaptainMotor M; static Transform T; static readonly float[] Rates = { 1 / 60f, 1 / 144f, 1 / 30f }; static float Dt; static double Row; static int Side; static float Jerk, WasY, WasV; static readonly bool Show = Environment.GetEnvironmentVariable("SHOW") != null; static bool Watch, _fresh;
    static LegSea Sea => LegSea.Current; static Transform Boat => Raft.Current.transform;
    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    /// One frame: the world, then the captain.
    static void Frame(Vector3 wish, bool jump = false, float push = 0f, float turn = 0f)
    {
        Sea?.Row(M.OnRaft, push != 0f || turn != 0f, Side, push, turn);
        Engine.Frame(Dt); if (Engine.Errors.Count > 0) { Check(false, Engine.Errors[0]); Engine.Errors.Clear(); }
        M.Tick(new CaptainMotor.Order { Wish = wish, JumpDown = jump, JumpHeld = jump, LoadSpeed = 1f, CanJump = true }, Dt);
        var p = T.position; if (float.IsNaN(p.x + p.y + p.z)) throw new Exception("lost");
        // How suddenly the body that is seen changes height.
        float y = p.y + M.StepLag, v = (y - WasY) / Dt; if (Show && Watch && !_fresh && MathF.Abs(y - WasY - WasV * Dt) > 0.08f) Console.WriteLine($"J {MathF.Abs(y - WasY - WasV * Dt):0.00} g {M.Grounded} raft {M.OnRaft} haul {M.Hauling} lag {M.StepLag:0.00} air {M.AirTime:0.00} v {WasV:0.0}->{v:0.0} pace {Flat(M.Velocity).magnitude:0.0} dt {Dt:0.000}"); if (Watch && !_fresh) Jerk = MathF.Max(Jerk, MathF.Abs(y - WasY - WasV * Dt)); WasY = y; WasV = _fresh ? 0f : v; _fresh = false;
    }
    static bool Until(float seconds, Func<Vector3> wish, Func<bool> done, out float took) { for (took = 0f; took < seconds; took += Dt) { Frame(wish()); if (done()) return true; } return false; }
    static Vector3 Toward(Vector3 to) { var d = Flat(to - T.position); return d.magnitude < 0.05f ? Vector3.zero : d.normalized; }

    static int Main(string[] a)
    {
        int seeds = a.Length > 0 ? int.Parse(a[0]) : 6, from = a.Length > 1 ? int.Parse(a[1]) : 0;
        Engine.Floor = p => ShipSolids.OverHull(p) ? ShipSolids.FloorBelow(p.x, p.z, p.y) : -1000f; Captain.Plan = "early"; Captain.Seed = from; Engine.Load(); OpenSea.Enabled = true;
        PlayerPrefs.SetInt((string)typeof(Practice).GetField("SeenKey", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetRawConstantValue(), 1);
        var bot = new GameObject("captain").AddComponent<Captain>(); Ground.Land = new GameObject("land").AddComponent<MeshCollider>();
        var body = new GameObject("walker"); T = body.transform; ShipProbe.Self = T; M = new CaptainMotor(body.AddComponent<CharacterController>());
        for (int s = from; s < from + seeds; s++)
        {
            Dt = Rates[s % Rates.Length]; bot.enabled = true; Captain.Idle = true;
            // The one playing the ship by rote goes down with her now and then: again.
            for (int go = 0; go < 6 && !(Run.State == RunState.Haul && Run.CanSail()); go++) { Run.RequestTitle(); Engine.Frame(Dt); Run.RequestStart(); for (double t = 0; t < 95 && Run.State != RunState.Haul; t += 1 / 60d) Engine.Frame(1 / 60d); }
            if (!Check(Run.State == RunState.Haul && Run.CanSail(), $"{s}: a haul to sail from, {Run.State}")) return 1;
            Run.RequestSail(); bot.enabled = false; Ground.Boards = Raft.Current.GetComponentInChildren<BoxCollider>(); One(s, $"seed {s}, {1 / Dt:0} a second"); Run.RequestTitle(); Engine.Frame(Dt);
        }
        foreach (var k in Took) { k.Value.Sort(); Console.WriteLine($"{k.Key}: median {k.Value[k.Value.Count / 2]:0.00}, most {k.Value[^1]:0.00}, of {k.Value.Count}"); }
        Console.WriteLine($"shore: {_checks} checks, {_wrong} wrong"); Console.WriteLine(_wrong == 0 ? "ALL GOOD" : "NOT GOOD"); return _wrong == 0 ? 0 : 1;
    }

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
        M.Warp(Boat.TransformPoint(new Vector3(0.2f, 0.03f, 0.35f)), 0f); for (int i = 0; i < 20; i++) Frame(Vector3.zero); Leaps(seed, at); M.Warp(Boat.TransformPoint(new Vector3(0.2f, 0.03f, 0.35f)), 0f); for (int i = 0; i < 20; i++) Frame(Vector3.zero); Check(M.OnRaft, at + ": standing on the raft");
        // Still on boards that move: the feet go nowhere.
        var spot = M.OnBoard; float slid = 0f; WasY = T.position.y; WasV = 0f; for (float t = 0; t < 6f; t += Dt) { Frame(Vector3.zero, false, 0.9f, 0.2f); slid = MathF.Max(slid, Flat(M.OnBoard - spot).magnitude); } Check(slid < 0.02f, $"{at}: standing still on a moving raft, slid {slid:0.000}");
        // Out there it takes a jump to leave her.
        foreach (float d in new[] { 0f, 90f, 180f, 270f }) { for (float t = 0; t < 1.5f; t += Dt) Frame(Quaternion.Euler(0f, d, 0f) * Vector3.forward); Check(M.OnRaft, $"{at}: walking at the edge at sea goes no further, {d}"); }
        // In, and back again, from any side.
        for (int k = 0; k < 4; k++)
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
        // Straight off over the bow and up the beach.
        Jerk = 0f; Check(Until(5f, () => Toward(isle), () => !M.OnRaft && M.Grounded && !Raft.Current.Contains(T.position, 0.1f), out took), $"{at}: off the raft on foot, on board {M.OnRaft}, {M.OnBoard}, depth {M.WaterDepth:0.0}"); Note("s from the middle of the raft to the sand", took); Note("jolt stepping off", Jerk);
        Jerk = 0f; Check(Until(8f, () => Toward(isle), () => M.WaterDepth < -0.4f && M.Grounded, out took), $"{at}: up out of the water, {M.WaterDepth:0.0}"); Note("s from there to dry sand", took);
        // Round everything there is.
        foreach (var sp in Sea.Plan.Shape.Spots.Where(x => x.Kind != SpotKind.Store).OrderBy(x => rng.Next()))
        {
            var to = Sea.Island.transform.TransformPoint(sp.At); var road = Road(T.position, to); if (!Check(road != null, $"{at}: a way to {sp.Kind}")) continue; int n = 0; float walked = 0f;
            Check(Until(90f, () => { walked += Dt; while (n < road.Count - 1 && Flat(road[n] - T.position).magnitude < 0.3f) n++; return Toward(road[n]); }, () => Flat(T.position - to).magnitude < 0.7f, out took), $"{at}: walking to {sp.Kind}, stopped {Flat(T.position - to).magnitude:0.0} m short at height {T.position.y:0.0}, next {(road[n] - T.position)}, on raft {M.OnRaft}, {M.OnBoard}, swimming {M.Swimming}, grounded {M.Grounded}, v {M.Velocity}, ground ahead {string.Join(" ", Enumerable.Range(0, 12).Select(q => (Ground.At(T.position.x + Toward(road[n]).x * q * 0.1f, T.position.z + Toward(road[n]).z * q * 0.1f, out _) - T.position.y).ToString("0.00")))}"); Note("s from one place ashore to the next", took);
        }
        Check(!M.Swimming && MathF.Abs(Ground.Rest(T.position, 0.33f, out _, out _) - 0.33f - T.position.y) < 0.25f, at + ": feet on the ground"); Note("jolt ashore", Jerk);
        // Back aboard from the beach, up each side, just by walking at her.
        for (int k = 0; k < 4; k++)
        {
            var side = Quaternion.Euler(0f, k * 90f, 0f) * Vector3.forward; var by = Boat.TransformPoint(new Vector3(side.x * 4.2f, 0f, side.z * 4f)); by.y = MathF.Max(Ground.At(by.x, by.z, out _), Sea.SeaAt(by) - 1f) + 0.1f; M.Warp(by, 0f); _fresh = true; for (float t = 0; t < 0.6f; t += Dt) Frame(Vector3.zero);
            float deep = M.WaterDepth; Jerk = 0f; Check(Until(8f, () => Toward(Boat.position), () => M.OnRaft, out took), $"{at}: up from side {k}, standing {deep:0.0} deep, now {M.OnBoard}, swimming {M.Swimming}, grounded {M.Grounded}"); Note("s back aboard from 4 m off", took); Note("jolt going aboard", Jerk);
            for (float t = 0; t < 0.5f; t += Dt) Frame(Vector3.zero); Check(M.OnRaft, $"{at}: and stays there, {k}");
        }
        // Shoulder to her from the shore side, and away.
        Until(4f, () => Toward(isle), () => !M.OnRaft && M.Grounded, out _); for (float t = 0; t < 0.3f; t += Dt) Frame(Toward(isle)); Sea.Ask(LegDeed.PushOff); M.ClimbAboard(); Check(Until(3f, () => Vector3.zero, () => M.OnRaft, out took), at + ": jumps aboard as she goes");
        for (float t = 0; t < 6f; t += Dt) { LegMotion.Aim((Sea.State.At - Sea.Plan.Island.At).normalized, Sea.State.Heading, out float push, out float turn); Frame(Vector3.zero, false, push, turn); } Check(!Sea.State.Aground && M.OnRaft && !Raft.Current.Beached, at + ": afloat again with the captain on her"); Watch = false;
    }

    /// A way a person would go: over ground no steeper than about forty degrees, and not through deep water.
    static List<Vector3> Road(Vector3 a, Vector3 b)
    {
        const float G = 0.8f; var isle = Sea.Island.transform; var la = isle.InverseTransformPoint(a); var lb = isle.InverseTransformPoint(b); (int, int) Cell(Vector3 p) => ((int)MathF.Round(p.x / G), (int)MathF.Round(p.z / G)); float H((int x, int z) c) => Sea.Plan.Shape.Height(c.x * G, c.z * G);
        // Nor over a bank between two easy places, for somebody as wide as a captain.
        bool Steep((int x, int z) c, (int x, int z) n) { float ax = c.x * G, az = c.z * G, dx = (n.x - c.x) * G / 4f, dz = (n.z - c.z) * G / 4f, d = MathF.Sqrt(dx * dx + dz * dz); for (int side = -1; side <= 1; side++) for (int i = 0; i < 4; i++) { float x = ax + dx * i - dz / d * side * 0.33f, z = az + dz * i + dx / d * side * 0.33f; if (MathF.Abs(Sea.Plan.Shape.Height(x + dx, z + dz) - Sea.Plan.Shape.Height(x, z)) > d * 1.1f) return true; } return false; }
        var start = Cell(la); var end = Cell(lb); var cost = new Dictionary<(int, int), float> { [start] = 0f }; var back = new Dictionary<(int, int), (int, int)>(); var open = new PriorityQueue<(int x, int z), float>(); open.Enqueue(start, 0f);
        while (open.TryDequeue(out var c, out _))
        {
            if (c == end) { var l = new List<Vector3> { b }; for (var q = c; q != start; q = back[q]) l.Add(isle.TransformPoint(new Vector3(q.x * G, H(q), q.z * G))); l.Reverse(); return l; }
            for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
                {
                    if (dx == 0 && dz == 0) continue; var n = (c.x + dx, c.z + dz); float d = G * MathF.Sqrt(dx * dx + dz * dz), h = H(n), up = MathF.Abs(h - H(c)) / d; if (h < -1f || up > 0.7f || Steep(c, n)) continue;
                    float w = cost[c] + d * (1f + up); if (cost.TryGetValue(n, out float had) && had <= w) continue; cost[n] = w; back[n] = c; open.Enqueue(n, w + G * MathF.Sqrt((n.Item1 - end.Item1) * (n.Item1 - end.Item1) + (n.Item2 - end.Item2) * (n.Item2 - end.Item2)));
                }
        }
        return null;
    }
}
