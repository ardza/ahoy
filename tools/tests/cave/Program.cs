// The game's captain and camera through the cave: in at one mouth and out at the other, looking about, turning round, backing out of the dead end.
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
    static Captain Me; const LegMore More = LegMore.WashedUp | LegMore.Crew; const float Dt = 1 / 60f; static LegSea Sea => LegSea.Current; static CavePlan C => Sea.Plan.Shape.Under; static readonly bool Show = Environment.GetEnvironmentVariable("SHOW") != null;
    static Vector3 Here => Ground.In(Me.transform.position); static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    sealed class Seen { public List<float> Back = new(), Jump = new(); public int Hidden, Frames, InRock, Longest, Run; public float Slow; }
    static readonly Dictionary<string, Seen> Views = new(); static Seen Now; static Vector3 _eye; static bool _had;

    static void Frame(Vector2 stick, float yaw, float pitch = 12f)
    {
        Controls.Move = stick; Controls.Look = default; Me.Rig.Yaw = Mathf.Repeat(yaw, 360f); Me.Rig.Pitch = pitch; Engine.Frame(Dt);
        if (Engine.Errors.Count > 0) { Check(false, Engine.Errors[0]); Engine.Errors.Clear(); if (_wrong > 10) throw new Exception("too many"); }
        if (Now == null) return; var eye = Me.Rig.transform.position; float back = (eye - Me.Eyeline).magnitude; Now.Back.Add(back); Now.Frames++;
        bool hides = (eye - (Me.transform.position + Vector3.up * 1.35f)).magnitude < 0.72f; if (hides) { Now.Hidden++; Now.Run++; Now.Longest = Math.Max(Now.Longest, Now.Run); } else Now.Run = 0;
        var l = Ground.In(eye); if (l.y < Sea.Plan.Shape.Height(l.x, l.z) - 0.4f && C.Rock(l) > 0.1f) { Now.InRock++; if (Show && Now.InRock < 5) Console.WriteLine($"  in the rock by {C.Rock(l):0.00} at {l}"); } if (_had) Now.Jump.Add((eye - _eye).magnitude); _eye = eye; _had = true;
    }

    static float Bearing(Vector3 world) => Mathf.Atan2(world.x, world.z) * Mathf.Rad2Deg;
    /// On foot along these points, the view turned the way they go as a hand does it, and off to the side by aside. Returns whether they got there.
    static bool Along(IReadOnlyList<Vector3> way, string who, Func<float, float> aside, float pitch = 12f, bool backwards = false)
    {
        float t = 0f, yaw = float.NaN; int at = 0; var last = Here; float still = 0f;
        while (at < way.Count)
        {
            var to = Flat(Ground.Out(way[at]) - Me.transform.position); if (to.magnitude < 0.55f) { at++; continue; }
            var ahead = Flat(Ground.Out(way[Math.Min(at + 2, way.Count - 1)]) - Me.transform.position); if (ahead.magnitude < 0.3f) ahead = to; float want = Bearing(ahead) + (backwards ? 180f : 0f); yaw = float.IsNaN(yaw) ? want : yaw + Mathf.Clamp(Mathf.DeltaAngle(yaw, want), -200f * Dt, 200f * Dt);
            float view = yaw + aside(t); float off = (Bearing(to) - view) * Mathf.Deg2Rad; Frame(new Vector2(Mathf.Sin(off), Mathf.Cos(off)), view, pitch); t += Dt;
            still = (Here - last).magnitude < 1f * Dt ? still + Dt : 0f; last = Here; if (still > 2.5f || t > 60f) return Check(false, $"{who}: stuck at {Here}, going to {way[at]}");
        }
        if (Now != null) Now.Slow = MathF.Max(Now.Slow, t); return true;
    }
    static void As(string view) { if (view == null) { Now = null; return; } if (!Views.TryGetValue(view, out Now)) Views[view] = Now = new Seen(); _had = false; Now.Run = 0; }
    static void Put(Vector3 local, float yaw) { Me.Teleport(Ground.Out(local + Vector3.up * 0.05f), yaw); Now = null; for (int i = 0; i < 40; i++) Frame(default, yaw); }
    static List<Vector3> Floors(IEnumerable<CavePlan.Point> p) => p.Select(q => new Vector3(q.At.x, 0f, q.At.z)).ToList();

    static int Hard, Inside;
    static int Main(string[] a)
    {
        int many = a.Length > 0 ? int.Parse(a[0]) : 6, from = a.Length > 1 ? int.Parse(a[1]) : 0; IslandShape.Bigger = IslandShape.Caves = true;
        Engine.Floor = p => ShipMotion.AtSea ? Ground.Below(p) : ShipSolids.OverHull(p) ? ShipSolids.FloorBelow(p.x, p.z, p.y) : -1000f; Engine.Load(); OpenSea.Enabled = true; Ground.Land = new GameObject("land").AddComponent<MeshCollider>();
        var g = new GameObject("captain"); g.transform.SetParent(new GameObject("player").transform, false); g.AddComponent<CharacterController>(); Me = g.AddComponent<Captain>(); for (int i = 0; i < 5; i++) Frame(default, 0f);
        for (int s = from, done = 0; done < many && s < from + many * 5; s++)
        {
            if (Run.State != RunState.Title) { Run.RequestTitle(); Frame(default, 0f); Frame(default, 0f); }
            var haul = new[] { "water", "hardtack", "oar", "lantern", "sailcloth" }; foreach (var id in haul) { var i = ItemSpawner.Live.First(x => x != null && x.Def.Id == id); Raft.Current.Take(i); }
            foreach (var f in RunDirector.Current.GetComponentsInChildren<CrewFigure>(true)) if (f.Mind.Id == "oda") { var now = f.Mind.Now; now.Phase = CrewPhase.Seated; now.Seat = 0; f.Mind.Follow(now, 0f); }
            typeof(RunDirector).GetMethod("Cast", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(RunDirector.Current, new object[] { LegSea.Lead((uint)(s * 977 + 3), haul, ItemCatalog.All.Select(d => d.Id).Where(i => !haul.Contains(i)), new[] { "oda" }, More) }); if (C == null) continue; done++;
            var shape = Sea.Plan.Shape; var near = new IslandMesher(shape); while (near.Step()) { }
            Ground.Lay(Sea.Island.transform, near.Tiles.Concat(CaveMesh.Build(shape, near.Heights, near.Side, near.Cell)), shape.Props.Select(p => (p, t: IslandShape.Boulder(p.Name, out float thick, out _) ? thick * p.Scale : p.Name == "isle_palm" || p.Name == "isle_palm_bent" ? 0.3f * p.Scale : IslandShape.Post(p))).Where(q => q.t > 0f).Select(q => new Vector4(q.p.At.x, q.p.At.y + (q.p.Name == "isle_boulder" ? 1.4f * q.p.Scale : 5f), q.p.At.z, q.t)));
            ShipProbe.Cave = p => C.Indoors(Ground.In(p)); ShipProbe.CaveSand = p => C.Sand(Ground.In(p));
            // Steps: sand by the pool, rock on most of the way through.
            { var strand = Ground.Out(C.OnStrand); Check(ShipProbe.Cave(strand) > 0.5f && !ShipProbe.OnRock(strand), $"island {s}: sand by the pool sounds like rock"); int hard = 0, inside = 0; foreach (var m in C.Mid) { var at = Ground.Out(m.At); if (ShipProbe.Cave(at) <= 0.5f) continue; inside++; if (ShipProbe.OnRock(at)) hard++; } Check(hard > 2 && hard < inside, $"island {s}: rock underfoot at {hard} of {inside} places"); Hard += hard; Inside += inside; }
            One($"island {s}{(shape.Mirror ? " mirrored" : "")}"); ShipProbe.Cave = ShipProbe.CaveSand = null;
        }
        Console.WriteLine($"steps in the cave: rock at {Hard} of {Inside} places on the way through, sand at the rest");
        foreach (var v in Views) { var q = v.Value; q.Back.Sort(); q.Jump.Sort(); Console.WriteLine($"{v.Key}: {q.Back[q.Back.Count / 10]:0.0} / {q.Back[q.Back.Count / 2]:0.0} m behind (tenth, half); too close to show them {100f * q.Hidden / q.Frames:0.0} % of the time, {q.Longest * Dt:0.0} s at a stretch; the view moves {q.Jump[q.Jump.Count / 2] * 100:0} cm a frame, 99 in 100 under {q.Jump[q.Jump.Count * 99 / 100] * 100:0}, most {q.Jump[^1] * 100:0}; in the rock {q.InRock} frames of {q.Frames}; slowest {q.Slow:0} s"); Check(q.InRock == 0, v.Key + ": the view never in the rock"); }
        Console.WriteLine($"gaps: {_through} of {_looks} lines of sight"); Console.WriteLine("lying there: " + string.Join(", ", What.GroupBy(x => x).Select(g => g.Key + " " + g.Count())) + $"; Oda stood waiting up to {Rests:0} s, in the end: {string.Join(", ", Where)}"); Check(CharacterController.Stuck < 0.06f, $"never pressed into the rock, {CharacterController.Stuck:0.00} m"); Console.WriteLine($"cave walk: {_checks} checks, {_wrong} wrong"); Console.WriteLine(_wrong == 0 ? "ALL GOOD" : "NOT GOOD"); return _wrong == 0 ? 0 : 1;
    }

    static object Of(object o, string f) => o?.GetType().GetField(f, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(o); static ShoreCrew Crew => (ShoreCrew)Of(Of(Sea, "crew"), "crew");
    static ItemObject[] Lying() => ItemSpawner.Live.Where(i => i != null && i.Number >= 0 && !i.Held && !i.Aboard && i.gameObject.activeInHierarchy && C.Holds(Ground.In(i.transform.position))).ToArray();

    /// What lies in there is there, once, stays there however long nobody comes, and can be carried out. Oda stays outside.
    static void Finds(string at, List<Vector3> way)
    {
        var l = Lying(); if (!Check(l.Length == 2, $"{at}: two things in the cave, {string.Join(", ", l.Select(i => i.Def.Id + " " + Ground.In(i.transform.position)))}")) return; What.AddRange(l.Select(i => i.Def.Id));
        Check(ItemSpawner.Live.Where(i => i != null && i.Number >= 0).GroupBy(i => i.Number).All(g => g.Count() == 1), at + ": nothing is there twice");
        var was = l.Select(i => i.transform.position).ToArray(); var far = Sea.Plan.Shape.Landing; Put(new Vector3(far.x, Sea.Plan.Shape.Height(far.x, far.y + 3f), far.y + 3f), 0f); for (int i = 0; i < 70 * 60; i++) Frame(default, 0f);
        for (int i = 0; i < 2; i++) Check((l[i].transform.position - was[i]).magnitude < 0.3f, $"{at}: {l[i].Def.Id} is still where it lay, after 70 s with nobody near");
        // Taken up, set down in the passage and left again: not carried to the beach either.
        var hands = (CaptainHands)typeof(Captain).GetFields(BindingFlags.Instance | BindingFlags.NonPublic).First(f => f.FieldType == typeof(CaptainHands)).GetValue(Me);
        foreach (var it in l) { var p = Ground.In(it.transform.position); Put(p + (C.Chamber - p).normalized * 0.7f, 0f); Check(hands.Take(it), $"{at}: {it.Def.Id} can be taken"); }
        var crew = Crew; if (Check(crew != null && crew.Ready && crew.Minds[1] != null, at + ": Oda is about"))
        {
            // In with something heavy for one, or without; through, and out at the other end.
            Put(way[0], 0f); var oda = crew.Minds[1]; bool inside = false, laden = false; var last = oda.At; float still = 0f; int n = 0;
            for (int round = 0; round < 2; round++) foreach (var q in round == 0 ? way : Enumerable.Reverse(way)) for (int k = 0; k < 90; k++)
                    {
                        var to = Flat(Ground.Out(q) - Me.transform.position); float b = Bearing(to); Frame(to.magnitude < 0.5f ? default : new Vector2(0f, 1f), b); n++;
                        if (C.Holds(Here)) { inside = true; laden |= crew.Scene.Captains[0].Laden; still = (oda.At - last).magnitude < 0.02f ? still + Dt : 0f; Rests = MathF.Max(Rests, still); } last = oda.At; if (to.magnitude < 0.5f) break;
                    }
            Check(inside, at + ": the captain was in there with her about"); Check(!laden, at + ": she holds nothing of theirs in the cave");
            // And if they stay in there: she has come to a mouth, or sat down again.
            Put(C.Chamber, 0f); for (int k = 0; k < 40 * 60; k++) Frame(default, 0f); var o = new Vector3(oda.At.x, 0f, oda.At.y); float to0 = Flat(C.Mouths[0].At - o).magnitude, to1 = Flat(C.Mouths[1].At - o).magnitude;
            Check(oda.Seated || Mathf.Min(to0, to1) < 9f, $"{at}: Oda waits by a mouth, {to0:0} and {to1:0} m off, {oda.Phase}"); Where.Add(oda.Seated ? "aboard" : $"{Mathf.Min(to0, to1):0} m"); Put(way[0], 0f); Frame(default, 0f);
        }
        // With something too heavy for one, which she would help with outside.
        if (crew != null && crew.Ready)
        {
            hands.DropAll(Me.transform.position, false, 0f); Put(way[0], 0f); int keg = ItemCatalog.All.FindIndex(d => d.Size == ItemSize.Heavy && !Raft.Current.Cargo.Any(c => c.Id == d.Id) && !Sea.GetComponentsInChildren<ItemObject>().Any(i => i.Def == d));
            var it = ItemSpawner.Bring(keg, Me.transform.position + Vector3.up * 0.3f, Quaternion.identity, Sea.transform); bool outside = false, within = false; Check(it != null && hands.Take(it), at + ": the heavy thing can be taken"); for (int k = 0; k < 60; k++) { Frame(default, 0f); outside |= crew.Scene.Captains[0].Laden; }
            foreach (var q in way) for (int k = 0; k < 240; k++) { var to = Flat(Ground.Out(q) - Me.transform.position); if (to.magnitude < 0.5f) break; Frame(new Vector2(0f, 1f), Bearing(to)); if (C.Holds(Here)) within |= crew.Scene.Captains[0].Laden; }
            Check(outside, $"{at}: outside she would help with the {ItemCatalog.All[keg].Id}"); Check(!within, at + ": inside she lets go of it"); Check((Flat(Here) - Flat(way[^1])).magnitude < 1.5f && it.Held, $"{at}: carried through to the other end, {Here}");
        }
        Check(!C.Holds(Here), at + ": out again"); foreach (var it in l) Check(!C.Holds(Ground.In(it.transform.position), 0f), $"{at}: {it.Def.Id} came out with them");
    }
    static readonly List<string> What = new(), Where = new(); static float Rests;

    static int _looks, _through;
    /// From all along the inside and from before both mouths, every way: never a look into the hill itself.
    static void Gaps(string at)
    {
        var eyes = C.Mid.Concat(C.Side).Select(q => new Vector3(q.At.x, C.Floor(q.At.x, q.At.z) + 1.4f, q.At.z)).Where(e => C.Rock(e) < -0.4f).ToList(); eyes.Add(C.Chamber + Vector3.up * 1.5f);
        foreach (var m in C.Mouths) foreach (float d in new[] { 0.6f, 1.5f, 3f, 5f }) foreach (float side in new[] { -1.5f, 0f, 1.5f }) { var e = m.At + m.Out * d + new Vector3(m.Out.z, 0f, -m.Out.x) * side; e.y = Sea.Plan.Shape.Height(e.x, e.z) + 1.6f; if (C.Crag(0, e) < 0.15f || C.Crag(1, e) < 0.15f || C.Rock(e) > 0f && e.y < Sea.Plan.Shape.Height(e.x, e.z)) continue; eyes.Add(e); }
        // Inside the hill, neither under the sky nor in the cave. Nobody can see that unless there is a hole to look through. Judged about the mouths, where a hole could be: far off the coarse ground cuts corners of the true one.
        var sh = Sea.Plan.Shape; bool Solid(Vector3 w) => ((w - C.Mouths[0].At).magnitude < 3f || (w - C.Mouths[1].At).magnitude < 3f) && C.Rock(w) > 0.12f && w.y < sh.Height(w.x, w.z) - 0.25f;
        bool Through(Vector3 e, Vector3 d, out Vector3 where) { Ground.Ray(e, d, 9f, out float f, out _); int run = 0; for (float t = 0.1f; t < f; t += 0.1f) if (!Solid(where = e + d * t)) run = 0; else if (++run >= 3) return true; where = default; return false; } // three in a row: a corner rounded off isn't a hole
        // One or two of some 290000 are a chink a finger wide, seen from one spot; a seam 5 cm wide gives two thousand.
        int bad = 0; Vector3 first = default, from = default; foreach (var e in eyes) for (int i = 0; i < 4000; i++) { float y = 1f - 2f * (i + 0.5f) / 4000f, r = MathF.Sqrt(1f - y * y), a = i * 2.39996f; _looks++; if (Through(e, new Vector3(r * MathF.Cos(a), y, r * MathF.Sin(a)), out var w)) { if (bad++ == 0) { first = w; from = e; } if (Show && bad < 12) Console.WriteLine($"  into the hill at {w} from {e}"); } }
        _through += bad; Check(bad <= 2, $"{at}: {bad} lines of sight out through a gap, the first at {first} from {from}");
    }

    static void One(string at)
    {
        // There on foot, from the path through the jungle and along the cove, and nothing in the place where Oda waits.
        { float k = Sea.Plan.Shape.Side; Vector3 L(float x, float z) => new Vector3(x * k, Sea.Plan.Shape.Height(x * k, z), z);
          for (int n = 0; n < 2; n++) { var w = C.Wait(C.Mouths[n].At - C.Mouths[n].Out * 3f); var to = new Vector3(w.x, 0f, w.y); Check(!Sea.Plan.Shape.Blocks(w.x, w.y, 0.4f) && !Sea.Plan.Shape.Props.Any(p => LegShore.Thick(p) > 0f && Flat(p.At - to).magnitude < LegShore.Thick(p) + 0.4f), $"{at}: room for Oda before mouth {n}");
            var from = n == 0 ? new[] { L(-9f, -2f), L(-6.5f, 3.4f), L(-6.6f, 6.3f), to } : new[] { L(-6f, 31.5f), L(-2.5f, 31f), to }; Put(from[0], Bearing(Flat(Ground.Out(from[1]) - Ground.Out(from[0])))); As(null); Along(from.Skip(1).ToList(), $"{at}: up to mouth {n}", t => 0f); } }
        Gaps(at); var way = new List<Vector3> { Wait(0) }; way.AddRange(Floors(C.Mid)); way.Add(Wait(1)); var home = Enumerable.Reverse(way).ToList(); float Face(List<Vector3> w) => Bearing(Flat(Ground.Out(w[1]) - Ground.Out(w[0])));
        Vector3 Wait(int n) { var w = C.Mouths[n].At + C.Mouths[n].Out * 2.2f; w.y = Sea.Plan.Shape.Height(w.x, w.z); return w; }
        Vector3 On(Vector3 p) { p.y = Mathf.Min(C.Floor(p.x, p.z), Sea.Plan.Shape.Height(p.x, p.z)); return p; }
        Put(way[0], Face(way)); As("straight through"); if (!Along(way, at + ": through", t => 0f)) return; As(null); Check((Flat(Here) - Flat(way[^1])).magnitude < 1.5f, at + ": out at the cove");
        Put(home[0], Face(home)); As("looking about on the way back"); Along(home, at + ": back again, looking about", t => 75f * Mathf.Sin(t * 1.7f), 6f); As(null);
        Put(On(C.Mid[6].At), Face(way)); As("walking backwards"); Along(way.Skip(7).ToList(), at + ": backwards", t => 0f, 14f, true); As(null);
        // On the spot, in the tightest places: all the way round, looking level, up and down.
        foreach (int i in new[] { 4, 8, 12, C.Mid.Count - 8, C.Mid.Count - 13 }) foreach (float pitch in new[] { -25f, 5f, 35f }) { Put(On(C.Mid[i].At), 0f); As("turning on the spot"); for (int k = 0; k < 150; k++) Frame(default, k * 2.4f, pitch); As(null); }
        // Into the pocket, and out of it backwards and forwards.
        int b = 0; float near = 99f; for (int i = 0; i < C.Mid.Count; i++) { float d = (C.Mid[i].At - C.Side[0].At).magnitude; if (d < near) { near = d; b = i; } } var into = way.Skip(1).Take(b + 1).Concat(Floors(C.Side).Skip(1).Take(C.Side.Count - 2)).ToList();
        Put(way[0], Face(way)); As("into the pocket"); Along(into, at + ": into the pocket", t => 0f); As("backing out of it"); Along(Enumerable.Reverse(into).Take(C.Side.Count).ToList(), at + ": out of the pocket", t => 0f, 12f, true); As(null);
        // Down to the strand, through the pool and up the other side.
        var pool = new List<Vector3> { C.OnStrand, C.Pool, C.Pool * 2f - C.OnStrand * 1f + (C.OnStrand - C.Pool) * 0.35f, C.Pool, C.Chamber }; Put(On(C.Chamber), 0f); As("in the chamber"); Along(pool.Select(Flat).ToList(), at + ": round the pool", t => 40f * Mathf.Sin(t * 1.3f)); As(null); Check(!Me.Swimming, at + ": the pool can be waded");
        // What was laid there can be reached: it lies on the floor, not in it.
        foreach (var p in new[] { C.OnStrand, C.InPocket }) { float f = Ground.In(new Vector3(0f, Ground.Below(Ground.Out(p + Vector3.up)), 0f)).y; Check(Mathf.Abs(f - p.y) < 0.15f, $"{at}: laid on the floor, {p.y:0.00} and {f:0.00}"); }
        Finds(at, way);
    }
}
