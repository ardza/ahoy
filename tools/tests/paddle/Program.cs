// One captain at an edge of the raft, holding what a person holds. Nothing below Controls is pretended.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

static class Program
{
    static int _checks, _wrong; static bool Check(bool ok, string what) { _checks++; if (!ok && ++_wrong <= 40) Console.WriteLine("WRONG " + what); return ok; }
    static Captain Me; static float Dt = 1 / 60f; static bool _grab; static LegSea Sea => LegSea.Current; static Transform Boat => Raft.Current.transform;
    static readonly bool Show = Environment.GetEnvironmentVariable("SHOW") != null;

    static void Frame(bool grab, Vector2 stick, Vector2 look = default)
    {
        Controls.GrabDown = grab && !_grab; Controls.GrabHeld = _grab = grab; Controls.Move = stick; Controls.Look = look;
        Engine.Frame(Dt); if (Engine.Errors.Count > 0) { Check(false, Engine.Errors[0]); Engine.Errors.Clear(); if (_wrong > 5) throw new Exception("too many"); }
    }

    static readonly string[] Load = { "water", "hardtack", "hammer", "lantern", "sailcloth" };
    static void SetOut(uint seed, bool oar, IEnumerable<string> crew)
    {
        if (Run.State != RunState.Title) { Run.RequestTitle(); Frame(false, default); Frame(false, default); }
        var haul = oar ? Load.Append("oar").ToArray() : Load;
        foreach (var id in haul) { var i = ItemSpawner.Live.First(x => x != null && x.Def.Id == id); Raft.Current.Take(i); }
        var left = ItemCatalog.All.Select(d => d.Id).Where(i => !haul.Contains(i));
        typeof(RunDirector).GetMethod("Cast", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(RunDirector.Current, new object[] { LegSea.Lead(seed, haul, left, crew, LegMore.None) });
        Ground.Boards = Raft.Current.GetComponentInChildren<BoxCollider>(); for (int i = 0; i < 40; i++) Frame(false, default);
    }
    static readonly (string Name, Vector3 At)[] Edges = { ("port", new Vector3(-1.5f, 0.03f, 0f)), ("starboard", new Vector3(1.5f, 0.03f, 0f)), ("bow", new Vector3(0f, 0.03f, 1.15f)), ("stern", new Vector3(0f, 0.03f, -1.15f)) };

    /// Stands them there, with the view this far round from the bow, and presses Grab.
    static bool Kneel(Vector3 at, float view, string who)
    {
        for (int i = 0; i < 5; i++) Frame(false, default); Me.Teleport(Boat.TransformPoint(at), Boat.eulerAngles.y); Me.Rig.Yaw = Mathf.Repeat(Boat.eulerAngles.y + view, 360f); for (int i = 0; i < 10; i++) Frame(false, default);
        Me.Rig.Yaw = Mathf.Repeat(Boat.eulerAngles.y + view, 360f); Frame(true, default); return Check(Me.Paddling, who + ": Grab at the edge paddles");
    }

    static int Main(string[] a)
    {
        Engine.Floor = p => ShipMotion.AtSea ? Ground.At(p.x, p.z, out _) : ShipSolids.OverHull(p) ? ShipSolids.FloorBelow(p.x, p.z, p.y) : -1000f; Ground.Open = true; Engine.Load(); OpenSea.Enabled = true; Ground.Land = new GameObject("land").AddComponent<MeshCollider>();
        var g = new GameObject("captain"); g.transform.SetParent(new GameObject("player").transform, false); g.AddComponent<CharacterController>(); Me = g.AddComponent<Captain>(); for (int i = 0; i < 5; i++) Frame(false, default);
        Afloat(); Settle(); Steer(); if (a.Length == 0 || a[0] != "settle") Voyage(a.Length > 0 ? int.Parse(a[0]) : 12);
        Console.WriteLine($"paddle: {_checks} checks, {_wrong} wrong"); Console.WriteLine(_wrong == 0 ? "ALL GOOD" : "NOT GOOD"); return _wrong == 0 ? 0 : 1;
    }

    /// Everything there is out there when she sets sail that isn't the raft, the captain or the island.
    static void Afloat()
    {
        SetOut(3, false, new[] { "pip" }); var about = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(q => q.gameObject.activeInHierarchy && !q.transform.IsChildOf(Boat) && !q.transform.IsChildOf(Me.transform.parent) && !q.transform.IsChildOf(Sea.Island.transform)).ToList();
        Check(about.All(q => q.transform.IsChildOf(Sea.transform) || q.GetComponentInParent<CrewFigure>() != null), "something of the ship's is still about"); var loose = ItemSpawner.Live.Count(i => i != null && i.gameObject.activeInHierarchy && !i.Aboard && i.Number >= 0); Check(loose == 0, $"{loose} of the ship's things loose in the water");
        Check(Sea.GetComponentsInChildren<ItemObject>().Count(i => i.gameObject.activeInHierarchy) == 3, "three things afloat");
    }

    /// From every edge, looking every way: under way with the first stroke, round to where they look, and then on it.
    static void Settle()
    {
        foreach (bool oar in new[] { false, true }) foreach (float view in new[] { 0f, 45f, -45f, 90f, -90f, 180f })
            {
                var sums = new List<float>[5]; for (int i = 0; i < 5; i++) sums[i] = new List<float>(); float most = 0f, over = 0f;
                foreach (var e in Edges) foreach (bool push in new[] { false, true }) foreach (float dt in new[] { 1 / 60f, 1 / 30f, 1 / 144f })
                        {
                            Dt = dt; string who = $"{(oar ? "oar" : "hands")}, {e.Name}, view {view:0}, {(push ? "Grab and forward" : "Grab alone")}, {1 / dt:0}/s"; SetOut(3, oar, new string[0]); if (!Kneel(e.At, view, who)) continue;
                            float asked = Me.Rig.Yaw, turned = 0f, was = Sea.State.Heading, line = -1f, bow = -1f, moves = -1f, swings = view == 0f ? 0f : -1f, course = -1f, past = 0f; int way = 0; bool met = false; float Off() => Chart2.Turn(Sea.State.Heading, asked);
                            for (float t = 0f; t < 30f; t += dt)
                            {
                                Frame(true, push ? new Vector2(0f, 1f) : default); float off = Off(), by = Sea.State.Heading - was; turned += by; was = Sea.State.Heading; most = MathF.Max(most, MathF.Abs(turned)); if (way == 0 && MathF.Abs(turned) > 15f) way = MathF.Sign(turned);
                                var v = Sea.State.Velocity; if (moves < 0f && Chart2.Dot(v - Sea.State.Drift, Chart2.Dir(Sea.State.Heading)) > 0.2f) moves = t; if (swings < 0f && MathF.Abs(Sea.State.Turning) > 10f) swings = t;
                                if (MathF.Abs(off) > 10f) bow = -1f; else if (bow < 0f) bow = t; if (v.magnitude < 0.2f || MathF.Abs(Chart2.Turn(Chart2.Heading(v), asked)) > 20f) course = -1f; else if (course < 0f) course = t;
                                if (MathF.Abs(off) < 3f) met = true; if (met) past = MathF.Max(past, MathF.Abs(off));
                            }
                            Check(MathF.Abs(Chart2.Turn(Me.Rig.Yaw, asked)) < 0.5f, $"{who}: the view stays where it was put, {Chart2.Turn(asked, Me.Rig.Yaw):0.0}"); Check(moves >= 0f && moves < 1.15f, $"{who}: moving ahead {moves:0.0} s after the press"); Check(swings >= 0f && swings < 1.15f, $"{who}: swinging {swings:0.0} s after the press");
                            Check(bow >= 0f && bow < (view == 180f ? 9f : 5.5f), $"{who}: within 10 degrees for good in {bow:0.0} s"); Check(past < 7f, $"{who}: {past:0} degrees off again after getting there"); Check(MathF.Abs(turned) < MathF.Abs(view) + 8f, $"{who}: turned {turned:0} degrees in all"); Check(course >= 0f, $"{who}: never on course");
                            over = MathF.Max(over, past); sums[0].Add(moves); sums[1].Add(swings); sums[2].Add(bow); sums[3].Add(course);
                        }
                string M(int i) { var l = sums[i]; l.Sort(); return l.Count == 0 ? "-" : $"{l[l.Count / 2]:0.0} ({l[^1]:0.0} at most)"; }
                Console.WriteLine($"{(oar ? "oar  " : "hands")} looking {view,4:0} from the bow. Seconds from the press: under way {M(0)}, swinging {M(1)}, bow within 10 degrees for good {M(2)}, going there {M(3)}. Off again by {over:0} at most, turned {most:0} at most");
            }
    }

    /// The view turned while they paddle, also right round past astern: she follows, smoothly and always the same way round.
    static void Steer()
    {
        float lag = 0f, jerk = 0f;
        foreach (float dt in new[] { 1 / 60f, 1 / 30f }) foreach (float pace in new[] { 12f, -12f, 18f, -18f, 60f, -60f }) foreach (var e in Edges)
                {
                    Dt = dt; SetOut(3, false, new string[0]); string who = $"{e.Name}, the view turning {pace:0} a second, {1 / dt:0}/s"; if (!Kneel(e.At, 0f, who)) continue; for (float t = 0f; t < 6f; t += dt) Frame(true, default);
                    float still = MathF.Abs(pace) > 30f ? 1.5f : 20f, wrongWay = 0f, was = Sea.State.Heading, w = Sea.State.Turning, turned = 0f, view = 0f;
                    for (float t = 0f; t < still + 8f; t += dt)
                    {
                        float look = t < still ? pace * dt : 0f; view += look; Frame(true, default, new Vector2(look, 0f)); float by = Sea.State.Heading - was; was = Sea.State.Heading; turned += by; if (t < still && t > 1.5f && MathF.Sign(by) != MathF.Sign(pace)) wrongWay += MathF.Abs(by);
                        jerk = MathF.Max(jerk, MathF.Abs(Sea.State.Turning - w) / dt); w = Sea.State.Turning; if (t < still && MathF.Abs(pace) < 30f && t > 2f) lag = MathF.Max(lag, MathF.Abs(view - turned));
                    }
                    Check(wrongWay < 3f, $"{who}: swung {wrongWay:0} degrees the other way"); Check(MathF.Abs(turned - view) < 8f, $"{who}: {turned:0} turned for {view:0} looked");
                }
        Console.WriteLine($"steering by the view: {lag:0} degrees behind it at most while it turns 12 or 18 a second; the swing changes by {jerk:0} degrees a second a second at most");
        // Pulled back, she backs, and doesn't come round.
        foreach (var e in Edges) { Dt = 1 / 60f; SetOut(3, false, new string[0]); Kneel(e.At, 0f, e.Name + ", stick back"); float from = Sea.State.Heading; for (float t = 0f; t < 10f; t += Dt) Frame(true, new Vector2(0f, -1f)); var v = Sea.State.Velocity; Check(Chart2.Dot(v, Chart2.Dir(from)) < -0.4f && MathF.Abs(Sea.State.Heading - from) < 12f, $"{e.Name}: stick back backs her, {Sea.State.Heading - from:0} turned"); }
    }

    /// Looks at the island and holds Grab, and nothing else, until she grounds.
    static void Voyage(int seeds)
    {
        foreach (bool oar in new[] { false, true })
        {
            var took = new List<float>(); Dt = 1 / 60f;
            for (int s = 1; s <= seeds; s++)
            {
                SetOut((uint)s * 131u, oar, s % 2 == 0 ? new[] { "pip", "oda" } : new string[0]); string who = $"seed {s}, {(oar ? "oar" : "hands")}"; if (!Kneel(Edges[s % 4].At, 0f, who)) continue; float t = 0f, round = 0f, was = Sea.State.Heading;
                while (!Sea.State.Aground && t < 420f)
                {
                    // Eyes on the island, as a hand on a mouse does it: now and then, not quite straight.
                    var to = Sea.Plan.World(Sea.Plan.Island.At) - Me.transform.position; float want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + 4f * Mathf.Sin(t * 0.7f), off = Mathf.DeltaAngle(Me.Rig.Yaw, want);
                    Frame(true, default, new Vector2(Mathf.Clamp(off, -120f * Dt, 120f * Dt), 0f)); t += Dt; round += MathF.Abs(Sea.State.Heading - was); was = Sea.State.Heading;
                }
                Check(Sea.State.Aground, $"{who}: the island reached, {Chart2.Dist(Sea.State.At, Sea.Plan.Island.At):0} m off after {t:0} s"); took.Add(t); if (Show) Console.WriteLine($"{who}: {t:0} s, turned {round:0} in all");
            }
            took.Sort(); Console.WriteLine($"{(oar ? "oar" : "hands")}, one captain looking at the island and holding Grab: median {took[took.Count / 2]:0} s, {took[0]:0}-{took[^1]:0}");
        }
    }
}
