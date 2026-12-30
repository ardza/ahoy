using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ahoy.UI;
using UnityEngine;

static class CargoTests
{
    const float Dt = 1f / 60f; static int _run, _failed; static readonly System.Random Dice = new System.Random(3);
    static void Check(bool ok, string what) { _run++; if (!ok) { _failed++; Console.WriteLine("FAIL  " + what); } }
    static float Bell(double sd) => (float)(sd * Math.Sqrt(-2 * Math.Log(1 - Dice.NextDouble())) * Math.Cos(2 * Math.PI * Dice.NextDouble()));
    static Vector2 To(float angle, float far = 1f) => CargoPick.Place(angle, far);
    static void Stick(CargoPick p, int[] n, Vector2 v, float seconds) { for (float t = 0; t < seconds; t += Dt) p.Tick(n, Vector2.zero, v, Dt); }
    static void Roll(CargoPick p, int[] n, float from, float to) { for (int i = 0; i <= 12; i++) p.Tick(n, Vector2.zero, To(from + (to - from) * i / 12f), Dt); }
    static void Mouse(CargoPick p, int[] n, Vector2 to, float seconds = 0.15f) { int steps = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt)); for (int i = steps; i > 0; i--) p.Tick(n, (to - p.At) / i / 1.15f, Vector2.zero, Dt); }

    static int Main()
    {
        int[] full = CargoTable.Kinds.Select(k => k.Things.Length).ToArray(); int kinds = full.Length;

        // Every item in the game is sorted, once.
        var root = AppContext.BaseDirectory; string items = Environment.GetEnvironmentVariable("AHOY") ?? "/home/user/ahoy"; string text = File.ReadAllText(items + "/Assets/Scripts/Core/Items.cs");
        var ids = Regex.Matches(text, "I\\(\"(\\w+)\", \"").Select(m => m.Groups[1].Value).ToList(); Check(ids.Count >= 27, $"found the items, {ids.Count}");
        foreach (var id in ids) Check(CargoTable.Kinds.Count(k => k.Things.Contains(id)) == 1, id + " belongs to one kind");
        Check(CargoTable.KindOf("something new", out int last) >= 0 && last > 0, "an unsorted thing still shows"); Check(full.Max() <= CargoPick.Most, "room for each kind");

        // Places never meet, for any number of things.
        for (int k = 0; k < kinds; k++) for (int n = 1; n <= CargoPick.Most; n++)
            for (int i = 0; i < n; i++)
            {
                Check(Mathf.Abs(Mathf.DeltaAngle(CargoPick.AngleOf(k, i, n), CargoTable.Kinds[k].Angle)) > 35f, "its own direction stays free");
                for (int j = 0; j < i; j++) Check(Vector2.Distance(To(CargoPick.AngleOf(k, i, n), CargoPick.Outer), To(CargoPick.AngleOf(k, j, n), CargoPick.Outer)) > 132f, $"{i} and {j} of {n} apart");
            }

        for (int k = 0; k < kinds; k++)
        {
            float mid = CargoTable.Kinds[k].Angle;
            for (int off = -30; off <= 30; off += 10)
            {
                var p = new CargoPick(); Stick(p, full, To(mid + off), 0.5f); Check(p.Kind == k && p.Open && p.Thing == -1, $"a push {off} off {CargoTable.Kinds[k].Name} opens it and takes nothing, got {p.Kind}/{p.Thing}");
            }
            for (int n = 1; n <= full[k]; n++) for (int i = 0; i < n; i++)
            {
                var c = (int[])full.Clone(); c[k] = n; float at = CargoPick.AngleOf(k, i, n);
                var p = new CargoPick(); Stick(p, c, To(mid), 0.05f); Roll(p, c, mid, at); Check(p.Kind == k && p.Thing == i, $"roll to {i} of {n} in {k}, got {p.Kind}/{p.Thing}");
                Stick(p, c, Vector2.zero, 0.2f); Check(p.Kind == k && p.Thing == i, "stands while the stick springs home"); Stick(p, c, Vector2.zero, 0.15f); Check(p.Kind == -1 && p.Thing == -1 && !p.Open, "then the kinds are back");
                p = new CargoPick(); Stick(p, c, To(mid), 0.05f); Roll(p, c, mid, at); Roll(p, c, at, mid); Check(p.Kind == k && p.Thing == -1, "back to its own direction: nothing");
                // Straight there with a mouse, over other kinds or through the middle.
                foreach (float s in new[] { 0.08f, 0.2f, 0.4f })
                { var m = new CargoPick(); Mouse(m, c, To(mid, CargoPick.Inner), 0.12f); Check(m.Kind == k && m.Thing == -1, "mouse onto the kind"); Mouse(m, c, To(at, CargoPick.Outer), s); Check(m.Kind == k && m.Thing == i, $"mouse straight to {i} of {n} in {k} in {s} s, got {m.Kind}/{m.Thing}"); }
            }
            // Lingering with the mouse on another kind opens that; so does going home first.
            for (int o = 0; o < kinds; o++) if (o != k)
            {
                var m = new CargoPick(); Mouse(m, full, To(mid, CargoPick.Inner)); Mouse(m, full, To(CargoTable.Kinds[o].Angle, CargoPick.Inner)); for (int i = 0; i < 20; i++) m.Tick(full, Vector2.zero, Vector2.zero, Dt); Check(m.Kind == o && m.Thing == -1, $"mouse from {k} to rest on {o}, got {m.Kind}/{m.Thing}");
                var p = new CargoPick(); Stick(p, full, To(mid), 0.1f); Stick(p, full, Vector2.zero, 0.3f); Stick(p, full, To(CargoTable.Kinds[o].Angle), 0.1f); Check(p.Kind == o, "through the middle to another kind");
            }
            var rest = new CargoPick(); Mouse(rest, full, To(mid, CargoPick.Inner)); Mouse(rest, full, Vector2.zero); for (int i = 0; i < 20; i++) rest.Tick(full, Vector2.zero, Vector2.zero, Dt); Check(rest.Kind == -1, "mouse home: the kinds");
            // An empty kind names itself, doesn't open and doesn't hold.
            var e = (int[])full.Clone(); e[k] = 0; var q = new CargoPick(); Stick(q, e, To(mid), 0.2f); Check(q.Kind == k && !q.Open && q.Thing == -1, "an empty kind doesn't open"); int next = (k + 1) % kinds; Roll(q, e, mid, mid + Mathf.DeltaAngle(mid, CargoTable.Kinds[next].Angle)); Check(q.Kind == next && q.Open, "and lets go to the next");
        }
        var drift = new CargoPick(); Stick(drift, full, new Vector2(0.3f, 0f), 1f); Check(drift.Kind == -1, "a drifting stick does nothing"); drift.Tick(full, new Vector2(30f, 0f), Vector2.zero, Dt); Check(drift.Kind == -1, "nor a nudge of the mouse");
        // On the line between two, a trembling thumb doesn't flicker.
        { var p = new CargoPick(); float a = CargoPick.AngleOf(0, 4, 8), b = CargoPick.AngleOf(0, 5, 8), mid = (a + b) * 0.5f; Stick(p, full, To(-36f), 0.05f); Roll(p, full, -36f, mid); int was = p.Thing, changes = 0; for (int i = 0; i < 300; i++) { p.Tick(full, Vector2.zero, To(mid + (i % 2 == 0 ? 2.5f : -2.5f)), Dt); if (p.Thing != was) { changes++; was = p.Thing; } } Check(changes <= 1, $"no flicker, {changes}"); }

        foreach (var (push, roll, least) in new[] { (8, 4, 0.99f), (12, 6, 0.95f), (15, 8, 0.87f) })
        {
            int right = 0, all = 0;
            for (int k = 0; k < kinds; k++) for (int i = 0; i < full[k]; i++) for (int r = 0; r < 300; r++) { all++; if (Clumsy(full, k, i, push, roll)) right++; }
            Console.WriteLine($"a thumb {push} off on the push and {roll} on the roll gets the right thing {100f * right / all:0.0}%"); Check(right >= all * least, "clumsy thumb");
        }
        Console.WriteLine($"{_run - _failed} of {_run} checks passed"); return _failed == 0 ? 0 : 1;
    }

    /// Somebody who never looks: pushes, waits, rolls, lets the stick go, and lets the button go up to a fifth of a second later.
    static bool Clumsy(int[] n, int k, int i, float push, float roll)
    {
        float R(float a, float b) => a + (b - a) * (float)Dice.NextDouble(); var p = new CargoPick(); float mid = CargoTable.Kinds[k].Angle, a0 = mid + Bell(push), to = CargoPick.AngleOf(k, i, n[k]) + Bell(roll), out_ = R(0.05f, 0.12f), wait = R(0f, 0.15f), go = Mathf.Abs(to - a0) / R(250f, 500f), end = out_ + wait + go + 0.08f, up = end + R(0f, 0.19f);
        for (float t = 0f; t < up; t += Dt)
        {
            float a = t < out_ + wait ? a0 : t < end - 0.08f ? Mathf.Lerp(a0, to, (t - out_ - wait) / go) : to, m = t < out_ ? t / out_ : t < end ? 1f : Mathf.Max(0f, 1f - (t - end) / 0.04f);
            p.Tick(n, Vector2.zero, To(a + Bell(1.5), m), Dt);
        }
        return p.Kind == k && p.Thing == i;
    }
}
