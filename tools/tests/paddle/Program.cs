// One captain at an edge of the raft, holding what a person holds. Nothing below Controls is pretended.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

static partial class Program
{
    static int _checks, _wrong; static bool Check(bool ok, string what) { _checks++; if (!ok && ++_wrong <= 40) Console.WriteLine("WRONG " + what); return ok; }
    static Captain Me; static float Dt = 1 / 60f; static bool _grab; static LegSea Sea => LegSea.Current; static Transform Boat => Raft.Current.transform;
    static readonly bool Show = Environment.GetEnvironmentVariable("SHOW") != null;

    static void Frame(bool grab, Vector2 stick, Vector2 look = default)
    {
        Controls.GrabDown = grab && !_grab; Controls.GrabHeld = _grab = grab; Controls.Move = stick; Controls.Look = look;
        Engine.Frame(Dt); if (Engine.Errors.Count > 0) { Check(false, Engine.Errors[0]); Engine.Errors.Clear(); if (_wrong > 5) throw new Exception("too many"); }
    }

    /// The paddle's button, held or let go: Throw. For one frame.
    static void Row(bool on, Vector2 stick = default, Vector2 look = default) { Controls.ThrowDown = on && !InputReader.ThrowHeld; InputReader.ThrowHeld = on; Frame(false, stick, look); Controls.ThrowDown = false; }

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

    /// Stands them there, with the view this far round from the bow, and presses Throw.
    static bool Kneel(Vector3 at, float view, string who)
    {
        for (int i = 0; i < 5; i++) Row(false); Me.Teleport(Boat.TransformPoint(at), Boat.eulerAngles.y); Me.Rig.Yaw = Mathf.Repeat(Boat.eulerAngles.y + view, 360f); for (int i = 0; i < 10; i++) Frame(false, default);
        Me.Rig.Yaw = Mathf.Repeat(Boat.eulerAngles.y + view, 360f); Row(true); return Check(Me.Paddling, who + ": Throw held at the edge paddles");
    }

    static int Main(string[] a)
    {
        Engine.Floor = p => ShipMotion.AtSea ? Ground.At(p.x, p.z, out _) : ShipSolids.OverHull(p) ? ShipSolids.FloorBelow(p.x, p.z, p.y) : -1000f; Ground.Open = true; Engine.Load(); OpenSea.Enabled = true; Ground.Land = new GameObject("land").AddComponent<MeshCollider>();
        var g = new GameObject("captain"); g.transform.SetParent(new GameObject("player").transform, false); g.AddComponent<CharacterController>(); Me = g.AddComponent<Captain>(); for (int i = 0; i < 5; i++) Frame(false, default);
        if (a.Length > 0 && a[0] == "edge") { FullEdges(); Console.WriteLine($"edge: {_checks} checks, {_wrong} wrong"); return _wrong == 0 ? 0 : 1; }
        if (a.Length > 0 && a[0] == "build") { int N(int i, int or) => a.Length > i ? int.Parse(a[i]) : or; if (a.Length > 1 && a[1] == "renew") Renewing(); else if (a.Length > 1 && a[1] == "where") Where(N(2, 0), N(3, 60)); else if (a.Length > 1 && a[1] == "wake") { Wakes(N(2, 0), N(3, 6)); WakesPlayed(); } else if (a.Length > 1 && a[1] == "oda") Building(N(2, 0), N(3, 6), "oda"); else Building(N(1, 0), N(2, 6)); Console.WriteLine($"build: {_checks} checks, {_wrong} wrong"); return _wrong == 0 ? 0 : 1; }
        if (a.Length > 0 && a[0] == "thieves") { IslandShape.Bigger = IslandShape.Caves = true; _more = LegMore.Body | LegMore.Fire; Each(a.Length > 1 ? int.Parse(a[1]) : 6); Console.WriteLine($"thieves: {_checks} checks, {_wrong} wrong"); return _wrong == 0 ? 0 : 1; }
        if (a.Length > 0 && a[0] == "body") { Hurts(a.Length > 1 ? int.Parse(a[1]) : 3); Console.WriteLine($"body: {_checks} checks, {_wrong} wrong"); return _wrong == 0 ? 0 : 1; }
        if (a.Length > 0 && a[0] == "make") { Makings(); Console.WriteLine($"make: {_checks} checks, {_wrong} wrong"); return _wrong == 0 ? 0 : 1; }
        if (a.Length > 0 && a[0] == "use") { Using_(); Console.WriteLine($"use: {_checks} checks, {_wrong} wrong"); return _wrong == 0 ? 0 : 1; }
        if (a.Length > 0 && a[0] == "buttons") { Buttons(); Console.WriteLine($"buttons: {_checks} checks, {_wrong} wrong"); return _wrong == 0 ? 0 : 1; }
        if (a.Length > 0 && a[0] == "map") { Reads(); Console.WriteLine($"map: {_checks} checks, {_wrong} wrong"); return _wrong == 0 ? 0 : 1; }
        if (a.Length > 0 && a[0] == "try") { Trials(); Console.WriteLine($"try: {_checks} checks, {_wrong} wrong"); return _wrong == 0 ? 0 : 1; }
        if (a.Length > 0 && a[0] == "fish") { Fishing_(); Console.WriteLine($"fish: {_checks} checks, {_wrong} wrong"); return _wrong == 0 ? 0 : 1; }
        if (a.Length > 0 && a[0] == "oyster") { Oyster_(); Console.WriteLine($"oyster: {_checks} checks, {_wrong} wrong"); return _wrong == 0 ? 0 : 1; }
        if (a.Length > 0 && a[0] == "fruit") { Fruit(a.Length > 1 ? int.Parse(a[1]) : 6); Console.WriteLine($"fruit: {_checks} checks, {_wrong} wrong"); return _wrong == 0 ? 0 : 1; }
        Afloat(); Settle(); Steer(); Fruit(3); if (a.Length == 0 || a[0] != "settle") Voyage(a.Length > 0 ? int.Parse(a[0]) : 12);
        Console.WriteLine($"paddle: {_checks} checks, {_wrong} wrong"); Console.WriteLine(_wrong == 0 ? "ALL GOOD" : "NOT GOOD"); return _wrong == 0 ? 0 : 1;
    }

    /// Everything there is out there when she sets sail that isn't the raft, the captain or the island.
    static void Afloat()
    {
        SetOut(3, false, new[] { "pip" }); var about = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(q => q.gameObject.activeInHierarchy && !q.transform.IsChildOf(Boat) && !q.transform.IsChildOf(Me.transform.parent) && !q.transform.IsChildOf(Sea.Island.transform)).ToList();
        Check(about.All(q => q.transform.IsChildOf(Sea.transform) || q.GetComponentInParent<CrewFigure>() != null), "something of the ship's is still about"); var loose = ItemSpawner.Live.Count(i => i != null && i.gameObject.activeInHierarchy && !i.Aboard && i.Number >= 0); Check(loose == 0, $"{loose} of the ship's things loose in the water");
        Check(Sea.GetComponentsInChildren<ItemObject>().Count(i => i.gameObject.activeInHierarchy) == Sea.Plan.Afloat, "the things afloat");
    }

    /// From every edge, looking every way: under way with the first stroke, round to where they look, and then on it.
    static void Settle()
    {
        foreach (bool oar in new[] { false, true }) foreach (float view in new[] { 0f, 45f, -45f, 90f, -90f, 180f })
            {
                var sums = new List<float>[5]; for (int i = 0; i < 5; i++) sums[i] = new List<float>(); float most = 0f, over = 0f;
                foreach (var e in Edges) foreach (bool push in new[] { false, true }) foreach (float dt in new[] { 1 / 60f, 1 / 30f, 1 / 144f })
                        {
                            Dt = dt; string who = $"{(oar ? "oar" : "hands")}, {e.Name}, view {view:0}, {(push ? "button and forward" : "button alone")}, {1 / dt:0}/s"; SetOut(3, oar, new string[0]); if (!Kneel(e.At, view, who)) continue;
                            float asked = Me.Rig.Yaw, turned = 0f, was = Sea.State.Heading, line = -1f, bow = -1f, moves = -1f, swings = view == 0f ? 0f : -1f, course = -1f, past = 0f; int way = 0; bool met = false; float Off() => Chart2.Turn(Sea.State.Heading, asked);
                            for (float t = 0f; t < 30f; t += dt)
                            {
                                Row(true, push ? new Vector2(0f, 1f) : default); float off = Off(), by = Sea.State.Heading - was; turned += by; was = Sea.State.Heading; most = MathF.Max(most, MathF.Abs(turned)); if (way == 0 && MathF.Abs(turned) > 15f) way = MathF.Sign(turned);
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
                    Dt = dt; SetOut(3, false, new string[0]); string who = $"{e.Name}, the view turning {pace:0} a second, {1 / dt:0}/s"; if (!Kneel(e.At, 0f, who)) continue; for (float t = 0f; t < 6f; t += dt) Row(true, default);
                    float still = MathF.Abs(pace) > 30f ? 1.5f : 20f, wrongWay = 0f, was = Sea.State.Heading, w = Sea.State.Turning, turned = 0f, view = 0f;
                    for (float t = 0f; t < still + 8f; t += dt)
                    {
                        float look = t < still ? pace * dt : 0f; view += look; Row(true, default, new Vector2(look, 0f)); float by = Sea.State.Heading - was; was = Sea.State.Heading; turned += by; if (t < still && t > 1.5f && MathF.Sign(by) != MathF.Sign(pace)) wrongWay += MathF.Abs(by);
                        jerk = MathF.Max(jerk, MathF.Abs(Sea.State.Turning - w) / dt); w = Sea.State.Turning; if (t < still && MathF.Abs(pace) < 30f && t > 2f) lag = MathF.Max(lag, MathF.Abs(view - turned));
                    }
                    Check(wrongWay < 3f, $"{who}: swung {wrongWay:0} degrees the other way"); Check(MathF.Abs(turned - view) < 8f, $"{who}: {turned:0} turned for {view:0} looked");
                }
        Console.WriteLine($"steering by the view: {lag:0} degrees behind it at most while it turns 12 or 18 a second; the swing changes by {jerk:0} degrees a second a second at most");
        // Pulled back, she backs, and doesn't come round.
        foreach (var e in Edges) { Dt = 1 / 60f; SetOut(3, false, new string[0]); Kneel(e.At, 0f, e.Name + ", stick back"); float from = Sea.State.Heading; for (float t = 0f; t < 10f; t += Dt) Row(true, new Vector2(0f, -1f)); var v = Sea.State.Velocity; Check(Chart2.Dot(v, Chart2.Dir(from)) < -0.4f && MathF.Abs(Sea.State.Heading - from) < 12f, $"{e.Name}: stick back backs her, {Sea.State.Heading - from:0} turned"); }
    }

    static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    static IEnumerable<Transform> Under(Transform t) { yield return t; for (int i = 0; i < t.childCount; i++) foreach (var c in Under(t.GetChild(i))) yield return c; }
    static Transform[] Named(string n) => Under(Me.transform).Where(x => x.name == n).ToArray();
    static int Hung() => Under(Sea.Island.transform).Count(x => x.name == "isle_fruit" && x.gameObject.activeInHierarchy);

    /// Every bush eaten bare by the real captain, by pressing Grab: what hangs is what is left, and the hand gets there and to the mouth.
    static void Fruit(int seeds)
    {
        var far = new List<float>(); var mouth = new List<float>(); float longest = 0f; int walks = 0;
        for (int s = 1; s <= seeds; s++)
        {
            Dt = s % 3 == 0 ? 1 / 30f : 1 / 60f; SetOut((uint)s * 77u, false, new[] { "pip" }); var bushes = Enumerable.Range(0, Sea.State.SpotCount).Where(i => Sea.Plan.Shape.Spots[Sea.Plan.Spots[i]].Kind == SpotKind.Fruit).ToArray(); int all = Hung(); Check(bushes.Length > 0 && all == 5 * bushes.Length, $"seed {s}: {all} hang on {bushes.Length} bushes");
            if (Show) Console.WriteLine(string.Join(" ", Under(Me.transform).Select(x => x.name)) + " // " + string.Join(" ", Under(Sea.Island.transform).Select(x => x.name)) + " state " + string.Join(" ", Sea.State.Spots));
            foreach (int b in bushes)
            {
                int left = 0;
                var mid = Sea.Island.transform.TransformPoint(Sea.Plan.Shape.Props.Where(q => q.Name == "isle_fruit_bush").OrderBy(q => (q.At - Sea.Plan.Shape.Spots[Sea.Plan.Spots[b]].At).sqrMagnitude).First().At);
                for (int k = 0; k < 6; k++)
                {
                    // Any side of it, facing it.
                    string who = $"seed {s}, bush {b}, fruit {k}"; float round = k * 67f + s * 31f; var stand = mid + Quaternion.Euler(0f, round, 0f) * new Vector3(0f, 0f, 1.15f); stand.y = Ground.At(stand.x, stand.z, out _) + 0.05f; Me.Teleport(stand, round + 180f); Me.Rig.Yaw = Mathf.Repeat(round + 180f, 360f); for (int i = 0; i < 25; i++) Frame(false, default);
                    // The last ones may hang on the far side: then they walk round to them.
                    if (k < 5 && Me.Focus?.Prompt != "Eat fruit")
                    {
                        walks++; var f = Under(Sea.Island.transform).Where(x => x.name == "isle_fruit" && x.gameObject.activeInHierarchy).OrderBy(x => Flat(x.position - mid)).First().position - mid; f.y = 0f; stand = mid + f.normalized * 1.15f; stand.y = Ground.At(stand.x, stand.z, out _) + 0.05f; Me.Teleport(stand, Mathf.Atan2(-f.x, -f.z) * Mathf.Rad2Deg); Me.Rig.Yaw = Me.transform.eulerAngles.y; for (int i = 0; i < 25; i++) Frame(false, default);
                    }
                    string prompt = Me.Focus?.Prompt; if (k == 5 && left > 0) { break; } if (k == 5) { Check(prompt != "Eat fruit", who + ": a prompt at a bare bush"); Frame(true, default); Frame(false, default); Check(!Captain.Eating, who + ": eats from a bare bush"); for (int i = 0; i < 30; i++) Frame(false, default); break; }
                    if (!Check(prompt == "Eat fruit", $"{who}: the prompt is {prompt ?? "nothing"}, standing {Flat(Me.transform.position - mid):0.00} off, asked for {Flat(stand - mid):0.00}, {Me.transform.position.y - mid.y:0.0} up, swims {Me.InWater}, eats {Captain.Eating}, can {Captain.CanEat}, bits {Sea.State.Spots[b]}, bush {mid}, me {Me.transform.position}")) { left++; continue; }
                    var at = Me.Focus.PromptPoint; float food = Sea.State.Food, t = 0f, close = 9f, lips = 9f; int held = 0, bitten = 0; bool cut = k == 3; Frame(true, default); Check(Captain.Eating, who + ": Grab eats");
                    var hand = Under(Me.transform).First(x => x.name == "hand_R"); var lip = Under(Me.transform).First(x => x.name == "mouth_R");
                    while (Captain.Eating && t < 4f)
                    {
                        Frame(false, cut && t > 0.5f ? new Vector2(0f, -1f) : default); t += Dt; close = MathF.Min(close, (hand.position - at).magnitude); lips = MathF.Min(lips, (hand.position - lip.position).magnitude);
                        if (Named("bite to eat").Any(x => x.gameObject.activeInHierarchy)) held++; if (Named("bitten").Any(x => x.gameObject.activeInHierarchy)) bitten++;
                        if (t > 0.35f && t < 1f) { int now = System.Numerics.BitOperations.PopCount(Sea.State.Spots[b]); Check(now == 4 - k + left, $"{who}: {now} left"); Check(Hung() == all - 1, $"{who}: {Hung()} hang of {all}"); }
                    }
                    all--; Check(cut ? t < 0.9f : t > 1.4f && t < 1.8f, $"{who}: took {t:0.00} s{(cut ? ", walked off" : "")}"); Check(held > 0 && (cut || bitten > 0), $"{who}: seen in the hand for {held} frames, bitten for {bitten}"); longest = MathF.Max(longest, close); far.Add(close); if (!cut) mouth.Add(lips);
                    for (int i = 0; i < 60; i++) Frame(false, default); Check(food > 0.95f || Sea.State.Food > food, $"{who}: fed, {food:0.00} to {Sea.State.Food:0.00}"); Check(!Named("bite to eat").Concat(Named("bitten")).Any(x => x.gameObject.activeInHierarchy), who + ": empty hands after");
                }
            }
        }
        Rest(); Left();
        far.Sort(); mouth.Sort(); Console.WriteLine($"fruit: the wrist comes within {far[far.Count / 2]:0.00} m of it, at worst {longest:0.00}; within {mouth[mouth.Count / 2]:0.00} m of the mouth, at worst {mouth[^1]:0.00}; {walks} of {far.Count} were on the far side");
    }

    /// The spring, and the food and water aboard: each has to be seen and to do some good.
    static void Rest()
    {
        Dt = 1 / 60f; SetOut(9, false, new string[0]); var body = Sea.Leg.Voyage.Body;
        void Look(string what, Vector3 to) { for (int i = 0; i < 20; i++) Frame(false, default); var w = to - Me.transform.position; Me.Teleport(Me.transform.position, Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg); Me.Rig.Yaw = Mathf.Repeat(Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg, 360f); for (int i = 0; i < 20; i++) Frame(false, default); Check(Me.Focus?.Prompt == what, $"{what}: the prompt is {Me.Focus?.Prompt ?? "nothing"}"); }
        void Have(string what, BodyAct act, Func<float> level, bool bites) { float was = level(); Frame(true, default); Frame(false, default); Ahoy.Net.CaptainState told = default; Me.Tell(ref told); Check(told.Act == (byte)act, $"{what}: told as {told.Act}"); float t = 0f; int seen = 0; while (Captain.Eating && t < 3f) { Frame(false, default); t += Dt; if (Named("bite to eat").Any(x => x.gameObject.activeInHierarchy)) seen++; } Check(t > 1.4f && t < 1.8f, $"{what}: {t:0.00} s"); Check(seen > 0 == bites, $"{what}: something in the hand for {seen} frames"); Check(level() > was + 0.1f, $"{what}: {was:0.00} to {level():0.00}"); }
        body.Water = body.Food = 0.3f; Frame(false, default);
        foreach (var (what, id, act) in new[] { ("Eat", "hardtack", BodyAct.Eat), ("Drink", "water", BodyAct.Drink) })
        {
            var item = ItemSpawner.Live.First(x => x != null && x.Def.Id == id).transform.position; var stand = item + (Boat.position - item).normalized * 0.6f; stand.y = Boat.position.y + 0.05f; Me.Teleport(stand, 0f); Look(what, item); Have(what, act, () => act == BodyAct.Eat ? Sea.State.Food : Sea.State.Water, act == BodyAct.Eat);
        }
        body.Water = 0.3f; var sp = Sea.Island.transform.TransformPoint(Sea.Plan.Shape.Spots.First(x => x.Kind == SpotKind.Spring).At); var by = sp + new Vector3(1.4f, 0f, 0f); by.y = Ground.At(by.x, by.z, out _) + 0.05f; Me.Teleport(by, 0f); Look("Drink", sp); Have("Drink", BodyAct.Drink, () => Sea.State.Water, false);
    }

    /// The thing left behind, pulled in from the water: from then on it is that thing itself, once, and can be taken off the raft.
    static void Left()
    {
        for (uint s = 1; s <= 6; s++)
        {
            Dt = 1 / 60f; SetOut(s * 51u, false, new string[0]); int n = Sea.State.Pieces[1].Kind - LegPlan.FirstItem; if (!Check(n >= 0, "something was left behind")) continue; string who = $"seed {s}, {ItemCatalog.All[n].Id}";
            Check(!ItemSpawner.Live.Any(i => i != null && i.Number == n && i.gameObject.activeInHierarchy), who + ": it is about already"); Sea.Leg.Voyage.PutLeg(Sea.Plan.PieceAt(1, Sea.State.Time) + new Vector2(2.5f, 0f), Sea.State.Heading); Frame(false, default); Sea.Ask(LegDeed.Reach, 1); for (int i = 0; i < 240; i++) Frame(false, default);
            var it = ItemSpawner.Live.Where(i => i != null && i.Number == n).ToList(); Check(it.Count == 1 && it[0].Aboard && it[0].gameObject.activeInHierarchy, $"{who}: {it.Count} of it aboard"); Check(!UnityEngine.Object.FindObjectsByType<ItemObject>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Any(i => i.Def.Id == ItemCatalog.All[n].Id && i.Number != n && i.gameObject.activeInHierarchy), who + ": its picture is still there"); if (it.Count != 1) continue;
            Check(Links.Raft.Cargo.Count(d => d.Id == it[0].Def.Id) == 1, who + ": once in the cargo"); for (int i = 0; i < 20; i++) Frame(false, default); var hands = (CaptainHands)typeof(Captain).GetField("_hands", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Me); Me.Teleport(Boat.TransformPoint(new Vector3(0.9f, 0.03f, 0f)), 0f); Frame(false, default); Check(hands.Take(it[0]) && Links.Player.Held.Any(d => d.Id == it[0].Def.Id), who + ": taken in hand"); for (int i = 0; i < 20; i++) Frame(false, default); Check(!it[0].Aboard, who + ": off the raft");
            // Ashore with it, as after any crossing: they walk, and find what lies there.
            hands.DropAll(Vector3.zero, true, 0f); var f = Sea.Island.transform.TransformPoint(Sea.Plan.Shape.Spots.First(x => x.Kind == SpotKind.Spring).At) + new Vector3(2.5f, 0f, 0f); f.y = Ground.At(f.x, f.z, out _) + 0.05f; Me.Teleport(f, 0f); bool walked = false, still = false;
            for (int i = 0; i < 90; i++) { Frame(false, new Vector2(0f, i < 50 ? 1f : 0f)); if (i < 50 && Me.Act == BodyAct.Move && !Me.OnRaft) walked = true; if (i == 89) still = Me.Velocity.magnitude < 0.2f; } Check(walked && still, who + ": on foot ashore, and seen to be");
        }
    }

    /// Looks at the island and holds Throw, and nothing else, until she grounds.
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
                    Row(true, default, new Vector2(Mathf.Clamp(off, -120f * Dt, 120f * Dt), 0f)); t += Dt; round += MathF.Abs(Sea.State.Heading - was); was = Sea.State.Heading;
                }
                Check(Sea.State.Aground, $"{who}: the island reached, {Chart2.Dist(Sea.State.At, Sea.Plan.Island.At):0} m off after {t:0} s"); took.Add(t); if (Show) Console.WriteLine($"{who}: {t:0} s, turned {round:0} in all");
            }
            took.Sort(); Console.WriteLine($"{(oar ? "oar" : "hands")}, one captain looking at the island and holding Grab: median {took[took.Count / 2]:0} s, {took[0]:0}-{took[^1]:0}");
        }
    }
}
