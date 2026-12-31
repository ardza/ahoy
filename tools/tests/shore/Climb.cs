// Jump pressed again and again against the steep sides of an island, from all round: nobody gets higher than one jump from where they last stood properly.
using System;
using System.Collections.Generic;
using System.Linq;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

static partial class Program
{
    /// On top of a boulder or a wall that stands there, clear of the slope beside it: how the bare ground lies under that is nothing to them.
    static bool OnThing(Vector3 at) { var l = Sea.Island.transform.InverseTransformPoint(at); return Ground.Stands(Sea.Plan.Shape, l.x, l.z, 0f) > Sea.Plan.Shape.Height(l.x, l.z) + 0.15f && Mathf.Abs(at.y - Ground.At(at.x, at.z, out _)) < 0.12f; }

    /// How steep the ground is under somebody's feet, in degrees: over their whole width, whatever the motor thinks of it.
    static float Lie(Vector3 at) { if (OnThing(at)) return 0f; var l = Sea.Island.transform.InverseTransformPoint(at); return MathF.Acos(Mathf.Clamp(Sea.Plan.Shape.Normal(l.x, l.z, 0.25f).y, -1f, 1f)) * 180f / MathF.PI; }

    /// Flat enough to be a ledge, right under their middle.
    static bool Firm(Vector3 at) { if (OnThing(at)) return true; var l = Sea.Island.transform.InverseTransformPoint(at); return Sea.Plan.Shape.Normal(l.x, l.z, 0.08f).y > 0.74f; }

    /// What the motor makes of the ground it stands on: how it lies over the body's width, and how far up and down the slope it goes on.
    static string Feels()
    {
        object Is(string n) => typeof(CaptainMotor).GetField(n, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(M);
        return $"last firm {Is("_firmY")} freed {Is("_freed")} coyote {Is("_coyote"):0.00} was G {M.Grounded} steep {Is("_steep")} air {M.AirTime:0.00}";
    }

    static readonly System.Reflection.FieldInfo Held = typeof(CaptainMotor).GetField("_freed", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    static bool AtNext;
    static void Climb(string at, int seed)
    {
        if (AtNext)
        {
            // Straight on to the second island, the way the voyage gets there.
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; var v = Sea.Leg.Voyage; typeof(Voyage).GetProperty("Arrived", F).SetValue(v, true); Engine.Frame(1 / 60d); Engine.Frame(1 / 60d); at += ", the second"; if (!Check(Sea.Plan.AtSecond, at + ": is there")) return;
        }
        Ground.Faces = true; const float G = 0.8f; var s = Sea.Plan.Shape; var isle = Sea.Island.transform; var rng = new System.Random(seed);
        float Ht(float x, float z) => s.Height(x, z); bool Free(float x, float z) => Ground.Stands(s, x, z, 0.5f) < -50f;
        // Every place at the foot of something steep: level enough to stand on, and two metres up within a metre and a bit.
        var feet = new List<(Vector3 at, float way)>(); for (float x = -88f; x <= 88f; x += G) for (float z = -88f; z <= 88f; z += G)
            {
                float h = Ht(x, z); if (h < 0.1f || !Free(x, z) || Lie(isle.TransformPoint(new Vector3(x, h, z))) > 40f) continue;
                for (int d = 0; d < 16; d++) { float a = d * MathF.PI / 8f, e = MathF.Sin(a), c = MathF.Cos(a); if (Ht(x + 1.3f * e, z + 1.3f * c) - h > 2.1f && Free(x + 0.65f * e, z + 0.65f * c) && Free(x + 1.3f * e, z + 1.3f * c)) feet.Add((new Vector3(x, h, z), d * 22.5f)); }
            }
        if (Environment.GetEnvironmentVariable("STEP") is string one1) { var w = one1.Split(','); feet = feet.OrderBy(q => (q.at - new Vector3(float.Parse(w[0]), 0f, float.Parse(w[1]))).sqrMagnitude - q.at.y * q.at.y + MathF.Abs(q.way - float.Parse(w[2]))).Take(1).ToList(); }
        int all = feet.Count; feet = feet.OrderBy(_ => rng.Next()).Take(int.TryParse(Environment.GetEnvironmentVariable("CLIFFS"), out int most) ? most : 120).ToList();
        // What one jump is worth, on the level, and at most: another for somebody who couldn't get down again.
        const float one = CaptainMotor.JumpSpeed * CaptainMotor.JumpSpeed / (2f * ShipMotion.GravityStrength);
        int up = 0; float worst = 0f; string where = null, tallest = null; string softs = ""; int soft = 0, chain = 0; float tall = 0f; var climbs = new List<float>(); var gains = new List<float>(); int over = 0; var by = new int[2];
        foreach (var (foot, way) in feet) for (int how = 0; how < 3; how++)
            {
                M.Warp(isle.TransformPoint(foot + Vector3.up * 0.05f), way); _fresh = true; for (float t = 0f; t < 0.2f; t += Dt) Frame(Vector3.zero);
                float last = T.position.y, gain = 0f, press = 0f; int ledges = 0; float high1 = last, start = last; string tr = "";
                for (float t = 0f; t < 5f; t += Dt)
                {
                    // Straight at it; to and fro across it; or every single frame.
                    float off = how == 1 ? 55f * MathF.Sign(MathF.Sin(t * 4f)) : 0f; press -= Dt; bool jump = how == 2 || press <= 0f; if (press <= 0f) press = 0.11f;
                    // A jump in the very frame of landing: they stood where they jumped from.
                    bool hold = Held != null && (bool)Held.GetValue(M); string before = Show ? Feels() : null; bool haul = M.Hauling; Frame(isle.rotation * Quaternion.Euler(0f, way + off, 0f) * Vector3.forward, jump, held: true); if (M.Hauling && !haul) by[0]++; if (M.JustJumped && T.position.y > last + 0.3f) { by[1]++; if (Show) { string F(string n) => typeof(CaptainMotor).GetField(n, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(M)?.ToString(); var g = (RaycastHit)typeof(CaptainMotor).GetField("_ground", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(M); Console.WriteLine($"J up {T.position.y - last:0.00} lie {Lie(T.position):0} normal {MathF.Acos(g.normal.y) * 57.3f:0} below {T.position.y - g.point.y:0.00} beside {Flat(g.point - T.position).magnitude:0.00} dist {g.distance:0.00} steep {F("_steep")} held {hold} has {F("_hasGround")} t {t:0.00} slip 0 | {foot} {way} {how} {before}"); } }
                    if (Show && Environment.GetEnvironmentVariable("STEP") != null) { var g = (RaycastHit)typeof(CaptainMotor).GetField("_ground", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(M); var q = isle.InverseTransformPoint(T.position); Console.WriteLine($"F {t:0.00} at {q.x:0.000},{q.y:0.000},{q.z:0.000} v {M.Velocity.x:0.00},{M.Velocity.y:0.00},{M.Velocity.z:0.00} n {g.normal.x:0.00},{g.normal.y:0.00},{g.normal.z:0.00} dist {g.distance:0.00} S {M.Sliding} G {M.Grounded} held {Held?.GetValue(M)}"); }
                    float y = T.position.y; if ((M.Grounded || M.JustJumped) && !M.Sliding && Lie(T.position) < 58f) last = y; if (haul && !M.Hauling && M.Grounded) { ledges++; if (Firm(T.position)) last = y; else { soft++; var q_ = isle.InverseTransformPoint(T.position); var l_ = s.Normal(q_.x, q_.z, 0.08f); softs += $"\n   {foot} heading {way} how {how}: to {q_}, {MathF.Acos(l_.y) * 57.3f:0} degrees, {T.position.y - start:0.0} up, {T.position.y - Ground.At(T.position.x, T.position.z, out _):0.00} over what is there, {T.position.y - isle.position.y - s.Height(q_.x, q_.z):0.00} over the bare ground, {By(T.position)}"; } } if (!M.Hauling) gain = MathF.Max(gain, y - last); high1 = MathF.Max(high1, y); if (tr.Length < 1500 && (int)(t * 20f) != (int)((t - Dt) * 20f)) tr += $"{(M.Hauling ? 'H' : M.Sliding ? 'S' : M.Grounded ? 'G' : 'a')}{y - isle.position.y:0.0}/{Lie(T.position):0} ";
                }
                climbs.Add(high1 - start); chain = Math.Max(chain, ledges); if (high1 - start > tall) { tall = high1 - start; tallest = $"{foot} heading {way}, how {how}, {ledges} ledges: {tr}"; }
                gains.Add(gain); if (gain > one * 1.12f + 0.1f) over++; if (gain > 2f * one + 0.5f) up++; if (gain > worst) { worst = gain; where = $"{foot} heading {way}, how {how}: {tr}"; }
                for (float t = 0f; t < 2f; t += Dt) Frame(Vector3.zero);
                // And wherever they end up, they can get away from there, on foot or with a jump.
                if (M.Swimming) continue; var end = T.position; bool away = false; for (int d = 0; d < 8 && !away; d++) for (float t = 0f; t < 1.2f && !away; t += Dt) { Frame(Quaternion.Euler(0f, d * 135f, 0f) * Vector3.forward, d > 3); away = Flat(T.position - end).magnitude > 0.8f; }
                for (float t = 0f; t < 6f && !away; t += Dt) { Frame(Quaternion.Euler(0f, 45f * (int)(t / 0.75f), 0f) * Vector3.forward, true); away = Flat(T.position - end).magnitude > 0.8f; }
                Check(away, $"{at}: gets away again, {foot} heading {way} how {how}, {By(T.position)}, lie {Lie(T.position):0}, grounded {M.Grounded}");
            }
        gains.Sort(); Console.WriteLine($"{at}: {all} steep sides, {feet.Count} tried in {gains.Count} ways; one jump {one:0.00} m; higher than that {over}, than two and a half {up}; gained: median {gains[gains.Count / 2]:0.0}, nine in ten under {gains[gains.Count * 9 / 10]:0.0}, most {worst:0.0} m; jumps off the slope {by[1]}, ledges {by[0]}"); climbs.Sort(); Console.WriteLine($"   from the foot of it to the highest they got in 5 s: median {climbs[climbs.Count / 2]:0.0}, nine in ten under {climbs[climbs.Count * 9 / 10]:0.0}, most {tall:0.0} m; ledges in one go at most {chain}, onto something not flat {soft}"); if (Show) Console.WriteLine("   " + tallest);
        Check(soft == 0, $"{at}: {soft} hauls onto something that is no ledge{softs}"); Check(feet.Count > 20, $"{at}: steep sides to try, {all}"); Check(up == 0, $"{at}: {up} climbs by jumping, the highest {worst:0.0} m: {where}"); Check(gains[gains.Count * 9 / 10] < one * 1.2f + 0.1f, $"{at}: nine in ten no higher than a jump, {gains[gains.Count * 9 / 10]:0.0} m"); Note("m gained by spamming jump", worst);
        Ground.Faces = false; M.Warp(Boat.TransformPoint(new Vector3(0.2f, 0.03f, 0.35f)), 0f); _fresh = true; Frame(Vector3.zero);
    }
}
