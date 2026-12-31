// Falling, lying there, getting up and a leak: the real captain, motor and buttons, alone. "PaddleTests body [islands]".
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

static partial class Program
{
    static BodyNow Mine => Sea.Body.Mine; static BodyMind Minds => Sea.Leg.Voyage.Bodies;
    static readonly FieldInfo Shows = typeof(Captain).GetField("_showing", BindingFlags.Instance | BindingFlags.NonPublic); static BodyAct Act => ((CaptainPose)Shows.GetValue(Me)).Act;
    static void Fill() { Body.Food = Body.Water = 0.9f; }
    static void For(float seconds, bool grab = false, Vector2 stick = default, bool use = false) { for (float t = 0f; t < seconds; t += Dt) Press(use, grab, stick); }
    static void HoldOn(float seconds) { For(seconds, true); Press(false); }
    static void Sound() { for (int i = 0; i < 6000 && (Mine.Limps || !Mine.Up || Mine.Weak > 0f); i++) { Fill(); Minds.Treat(0, 200f); if (Mine.Phase == DownPhase.Down) Press(false, i % 200 < 150); else Press(false); } Fill(); For(BodyRules.Spared + 0.2f); Check(Mine.Up && !Mine.Limps && Mine.Weak <= 0f, "sound again before the next"); }
    static Vector3 Isle(float x, float z) { var p = Sea.Island.transform.TransformPoint(new Vector3(x, 0f, z)); p.y = Ground.At(p.x, p.z, out _); return p; }
    /// Level ground with nothing on it, so high above the sea.
    static Vector3 Level(float low, float high)
    {
        var s = Sea.Plan.Shape; for (int k = 0; k < 9000; k++) { float a = k * 2.4f, r = Mathf.Sqrt(k / 9000f) * s.Extent, x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r, h = s.Height(x, z); if (h < low || h > high || s.Slope(x, z) > 6f || s.Blocks(x, z, 1.6f) || !Sea.Leg.Shore.Reached(x, z)) continue; return Isle(x, z); }
        return Vector3.zero;
    }
    /// Somewhere to lie with trees close by.
    static Vector3 Wood()
    {
        var s = Sea.Plan.Shape; for (int k = 0; k < 9000; k++) { float a = k * 2.4f, r = Mathf.Sqrt(k / 9000f) * s.Extent, x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r, h = s.Height(x, z); if (h < 1.6f || s.Slope(x, z) > 12f || s.Blocks(x, z, 0.9f) || !Sea.Leg.Shore.Reached(x, z)) continue; int n = 0; for (int i = 0; i < 12; i++) if (s.Blocks(x + Mathf.Sin(i * 0.5236f) * (i % 2 == 0 ? 3f : 5.5f), z + Mathf.Cos(i * 0.5236f) * (i % 2 == 0 ? 3f : 5.5f), 0.8f)) n++; if (n >= 3) return Isle(x, z); }
        return Vector3.zero;
    }
    static void FallFrom(Vector3 ground, float high) { Me.Teleport(ground + Vector3.up * high, 0f); For(3f); }
    static string Is() { var m = Mine; return m.Phase != DownPhase.Up ? m.Phase.ToString() : m.Limps ? "limps" : "sound"; }

    static void Hurts(int islands)
    {
        IslandShape.Bigger = IslandShape.Caves = true; _more = LegMore.Body | LegMore.Fire; Aboard(11, "water", "hardtack", "limes", "rum", "blanket"); ShipMotion.Gale = 0f; /* set out without the menu: its storm is still on */ if (!Check(Sea.Body != null, "there are bodies")) return; Fill(); For(1f); for (int i = 0; i < 4000 && !Sea.Leg.Shore.Ready; i++) Press(false);
        var up = Level(1.6f, 40f); Check(up != Vector3.zero, "level ground inland");
        foreach (float dt in new[] { 1 / 60f, 1 / 30f, 1 / 144f }) foreach (var (high, want) in new[] { (1.5f, "sound"), (2.8f, "sound"), (4f, "sound"), (6f, "limps"), (9f, "Down") })
            {
                Dt = dt; Sound(); FallFrom(up, high); Check(Is() == want, $"from {high} m at {1 / dt:0} a second: {Is()}"); if (want != "Down") continue;
                For(5f); HoldOn(BodyRules.HoldAlone + 0.2f); For(8f); Check(Mine.Up && Mine.Weak > 0f, "gets up by holding Grab: " + Is());
            }
        Dt = 1 / 60f; var beach = Level(0.4f, 1.1f); if (Check(beach != Vector3.zero, "level sand")) { Sound(); FallFrom(beach, 5.6f); Check(Is() == "sound", "5.6 m on sand: " + Is()); }
        // Deep water saves.
        { var s = Sea.Plan.Shape; Sound(); Vector3 deep = default; for (float r = s.Extent * 0.4f; r < s.Extent * 1.8f; r += 0.5f) if (s.Height(r, 0f) < -2.5f) { deep = Sea.Island.transform.TransformPoint(new Vector3(r, 0f, 0f)); break; } Check(deep != default, "deep water"); Me.Teleport(new Vector3(deep.x, 14f, deep.z), 0f); For(3f); Check(Is() == "sound" && Me.InWater, $"14 m into deep water: {Is()} {Me.InWater}"); }

        // Lying there: the stick and the buttons do nothing; Grab held from before doesn't count; let go too soon neither.
        Sound(); Me.Teleport(up, 0f); Rest(20); For(0.3f, true); Sea.Body.Hurt(Ahoy.AtSea.Blow.Down, HurtBy.Fall); var lay = Me.transform.position; For(6f, true, new Vector2(0f, 1f), true); Check(Mine.Phase == DownPhase.Down && Flat(Me.transform.position - lay) < 0.3f, $"lies there, {Is()} {Flat(Me.transform.position - lay):0.0} m"); Check(Act == BodyAct.Down, "and is seen to: " + Act);
        Press(false); Press(false); Check(Me.Focus != null && Me.Focus.Prompt == "Get up", "the prompt: " + Me.Focus?.Prompt); HoldOn(0.8f); Rest(5); Check(Mine.Phase == DownPhase.Down, "let go too soon"); HoldOn(BodyRules.HoldAlone + 0.2f); Rest(3); Check(Mine.Phase == DownPhase.Rising && Mine.How == HowUp.Alone, "gets up: " + Is());
        For(BodyRules.Shut + 1f); Check(Act == BodyAct.WakeAlone, "seen getting up: " + Act); For(7f); var from = Me.transform.position; For(1f, false, new Vector2(0f, 1f)); Check(Flat(Me.transform.position - from) > 0.6f, $"and walks: {Flat(Me.transform.position - from):0.0} m in a second"); Rest(30);

        // A leak.
        Sound(); Me.Teleport(up, 0f); Rest(20);
        foreach (bool much in new[] { false, true })
        {
            Minds.Peed(0, 1f); if (much) for (int i = 0; i < 6; i++) { Body.Water = 0.1f; Minds.Fed(0, 0f, 1.2f); } Rest(30); float had = Mine.Full, t = Leak(12f); Console.WriteLine($"  a leak with {had:0.00} in them: {t:0.0} s"); Check(much ? t > 9f : t > 3f && t < 6f, "how long: " + t); Rest(30); Check(Mine.Full < had * 0.4f + 0.05f, $"it is out of them: {had:0.00} to {Mine.Full:0.00}");
        }
        Body.Water = 0.1f; Minds.Fed(0, 0f, 1.2f); Rest(20); { float t = Leak(12f, 1f); Check(t < 1.6f && t > 0.5f, "walking off ends it: " + t); }
        Rest(30); Body.Water = 0.1f; Rest(20); { float t = Leak(3f); Check(t < 0.3f, "parched, there is nothing: " + t); } Fill(); Rest(20);
        // With something in the arms: put down for it, and picked up again.
        Rest(30); Stand(0f, 0f, 0f); if (Check(Me.TakeFromRaft(Thing("blanket")), "a blanket in the arms")) { Rest(20); Me.Teleport(up, 0f); Rest(20); bool held = InHands("blanket"); Leak(12f); Rest(40); Check(held && InHands("blanket"), $"what they carried is in their arms again: {held} {InHands("blanket")}"); Drop(); Rest(20); }

        float Pace() { Me.Teleport(up, 0f); Rest(20); var a = Me.transform.position; For(0.7f, false, new Vector2(0f, 1f)); return Flat(Me.transform.position - a) / 0.7f; }
        Sound(); float well = Pace(); Body.Water = 0.01f; Rest(20); float dry = Pace(); Fill(); Minds.Hurt(0, Ahoy.AtSea.Blow.Limp, HurtBy.Fall); Rest(20); float lame = Pace(); Console.WriteLine($"  walks {well:0.0} m/s, parched {dry:0.0}, limping {lame:0.0}"); Check(dry <= well + 0.01f && lame < well * 0.8f, "slower");

        // Down again before they are over it: the end, by the game's own way.
        Sound(); Sea.Body.Hurt(Ahoy.AtSea.Blow.Down, HurtBy.Fall); For(5f); HoldOn(2f); For(9f); Check(Mine.Up && Mine.Weak > 0f, "up and weak: " + Is()); Sea.Body.Hurt(Ahoy.AtSea.Blow.Down, HurtBy.Shark); For(BodyRules.OverAfter + 3f); Check(Run.State == RunState.Haul && !HaulResult.Survived, "the run is over: " + Run.State);

        Thieves(islands); Strolls(islands); _more = LegMore.None;
    }

    /// Something has been at their things, wherever they lay: one at most, never what is needed, and it can be got at.
    static void Thieves(int islands)
    {
        var by = new Dictionary<Thief, int>(); var where = new Dictionary<string, (int woke, int came)>(); string Place(Vector3 p) { var th = typeof(LegBody).GetField("thief", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Sea.Body); return ((LegThief)th).Where(p).ToString(); } int woke = 0, eaten = 0; float furthest = 0f; string[] about = { "blanket", "limes", "spyglass", "hammer" };
        for (int s = 1; s <= islands; s++)
        {
            Aboard((uint)s * 37u + 5u, "water"); ShipMotion.Gale = 0f; For(1f); for (int i = 0; i < 4000 && !Sea.Leg.Shore.Ready; i++) Press(false); Check(Sea.Leg.Shore.Ready, "the shore is known"); var u = Sea.Plan.Shape.Under; var places = new List<Vector3> { Level(0.4f, 1.1f), Level(3f, 60f), Wood(), Wood() };
            if (u != null) for (int k = 0; k < 16; k++) { float a = k * 0.39f, x = u.Pool.x + Mathf.Sin(a) * (u.PoolR + 1.8f), z = u.Pool.z + Mathf.Cos(a) * (u.PoolR + 1.8f); var l = new Vector3(x, u.Floor(x, z), z); if (!u.Holds(l, 0.2f)) continue; places.Add(Sea.Island.transform.TransformPoint(l)); break; }
            foreach (var place in places) for (int k = 0; k < 3; k++)
                {
                    if (place == Vector3.zero || Run.State != RunState.Sea) continue; Sound(); Me.Teleport(place + Vector3.up * 0.05f, 0f); Rest(10);
                    for (int m = 0; m < about.Length; m++) { if (m == 1 && k != 0 && Thing("limes") == null) continue; if (m == 1 && k != 0) { Sea.Gone(Thing("limes")); continue; } var d = ItemCatalog.All.First(x => x.Id == about[m]); ItemSpawner.Lie(d, place + Quaternion.Euler(0f, 90f * m, 0f) * new Vector3(0f, 0f, 1.2f), Vector3.up, 0f, out var pos, out var rot); var t = Thing(about[m]) ?? ItemSpawner.Bring(ItemCatalog.All.IndexOf(d), pos, rot, Sea.transform); if (t == null) continue; t.transform.SetPositionAndRotation(pos, rot); t.Body.isKinematic = true; }
                    var before = ItemSpawner.Live.Where(i => i != null && i.gameObject.activeInHierarchy && !i.Aboard && Flat(i.transform.position - place) < 5f).ToDictionary(i => i, i => i.transform.position); int turn = Sea.State.Bodies.Mark.Turn; Sea.Body.Hurt(Ahoy.AtSea.Blow.Down, HurtBy.Struck); For(4.6f); HoldOn(2f); Rest(20); if (!Check(Mine.Phase == DownPhase.Rising, "gets up to see: " + Is())) continue; woke++;
                    var gone = before.Keys.Where(i => i == null || !i.gameObject.activeInHierarchy).ToList(); var moved = before.Keys.Where(i => i != null && i.gameObject.activeInHierarchy && Flat(i.transform.position - before[i]) > 1f).ToList(); bool came = Sea.State.Bodies.Mark.Turn != turn; { string w = Place(place); var c = where.GetValueOrDefault(w); where[w] = (c.woke + 1, c.came + (came ? 1 : 0)); } string who = $"seed {s}, {Sea.State.Bodies.Mark.Who}";
                    Check(gone.Count + moved.Count == (came ? 1 : 0), $"{who}: one at most, {gone.Count} gone {moved.Count} moved, came {came}"); Check(!gone.Concat(moved).Any(i => i != null && i.Def.Id is "hammer" or "rope" or "water"), who + ": what is needed is left alone"); if (!came) continue; by[Sea.State.Bodies.Mark.Who] = by.GetValueOrDefault(Sea.State.Bodies.Mark.Who) + 1; eaten += gone.Count; Check(Under(Sea.transform).Any(x => x.name == "marks"), who + ": there are marks");
                    foreach (var i in moved) { furthest = Mathf.Max(furthest, Flat(i.transform.position - before[i])); var l = Sea.Island.transform.InverseTransformPoint(i.transform.position); bool cave = u != null && u.Holds(l, 0.5f); Check(cave || Sea.Leg.Shore.Reached(l.x, l.z), who + ": can be walked to"); Check(Mathf.Abs(l.y - (cave ? u.Floor(l.x, l.z) : Sea.Plan.Shape.Height(l.x, l.z))) < 0.8f, $"{who}: lies on the ground, {l}"); }
                }
        }
        Each(islands);
        Console.WriteLine($"  woke alone {woke} times: {string.Join(", ", by.Select(x => x.Key + " " + x.Value))}; {eaten} eaten; the rest at most {furthest:0} m off; {string.Join(", ", where.Select(x => $"{x.Key} {x.Value.came} of {x.Value.woke}"))}");
    }

    /// Every thief at its own things, asked directly: this engine knows no caves to stand in. How often it finds somewhere to go with them.
    static void Each(int islands)
    {
        var tried = new Dictionary<string, (int n, int came)>();
        for (int s = 1; s <= islands; s++)
        {
            Aboard((uint)s * 41u + 3u, "water"); ShipMotion.Gale = 0f; For(1f); for (int i = 0; i < 4000 && !Sea.Leg.Shore.Ready; i++) Press(false); Check(Sea.Leg.Shore.Ready, "the shore is known"); var thief = (LegThief)typeof(LegBody).GetField("thief", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Sea.Body); var u = Sea.Plan.Shape.Under; var places = new List<Vector3> { Level(0.4f, 1.1f), Level(3f, 60f), Wood() };
            if (u != null) for (int k = 0; k < 16; k++) { float a = k * 0.39f, x = u.Pool.x + Mathf.Sin(a) * (u.PoolR + 1.8f), z = u.Pool.z + Mathf.Cos(a) * (u.PoolR + 1.8f); var l = new Vector3(x, u.Floor(x, z), z); if (u.Holds(l, 0.2f)) { places.Add(Sea.Island.transform.TransformPoint(l)); break; } }
            foreach (var place in places) foreach (var id in new[] { "blanket", "spyglass", "limes", "rum" }) for (int k = 0; k < 12; k++)
                    {
                        if (place == Vector3.zero) continue; var d = ItemCatalog.All.First(x => x.Id == id); var t = Thing(id) ?? ItemSpawner.Bring(ItemCatalog.All.IndexOf(d), place, Quaternion.identity, Sea.transform); if (t == null) continue; if (t.Aboard || t.Number < 0) continue; // the ones afloat are only for show
                        t.Body.isKinematic = true; t.transform.position = place + new Vector3(0.8f, 0.1f, 0f); Me.transform.position = place; Sea.State.Time += 1.37f; int was = Minds.Mark.Turn; bool came = thief.Comes(0, Me, Minds); string key = $"{thief.Where(place)} {id}"; var c = tried.GetValueOrDefault(key); tried[key] = (c.n + 1, c.came + (came ? 1 : 0));
                        if (came) { Check(Minds.Mark.Turn == (byte)(was + 1), key + ": one mark"); var m = Minds.Mark; Check((m.To - m.From).magnitude < 15f + 12f, $"{key}: not far, {(m.To - m.From).magnitude:0}"); if (thief.Where(place).ToString() == "Cave") Check(u.Holds(m.To, 0.5f), key + ": stays in the cave"); }
                        t = Thing(id); if (t != null) t.transform.position = place + Vector3.up * 40f;
                    }
        }
        Console.WriteLine("  comes to, of so often: " + string.Join(", ", tried.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value.came}/{x.Value.n}")));
    }

    /// Walking and jumping about hurts nobody who doesn't go over an edge.
    static void Strolls(int islands)
    {
        int walked = 0, hurt = 0; var rng = new System.Random(5); var falls = new List<string>();
        for (int s = 1; s <= islands; s++)
        {
            Aboard((uint)s * 53u + 9u, "water"); ShipMotion.Gale = 0f; For(1f); for (int i = 0; i < 4000 && !Sea.Leg.Shore.Ready; i++) Press(false); Check(Sea.Leg.Shore.Ready, "the shore is known");
            for (int k = 0; k < 12; k++)
            {
                Fill(); float e = Sea.Plan.Shape.Extent; var start = Isle((float)(rng.NextDouble() - 0.5) * 1.4f * e, (float)(rng.NextDouble() - 0.5) * 1.4f * e); if (start.y < 0.4f) continue; Me.Teleport(start + Vector3.up * 0.05f, 0f); Me.Rig.Yaw = rng.Next(360); Rest(10); if (Is() != "sound") { Sound(); continue; } walked++;
                float top = Me.transform.position.y; for (int f = 0; f < 500; f++) { Controls.JumpDown = f % 90 == 0; Press(false, false, new Vector2(0f, 1f)); Controls.JumpDown = false; float y = Me.transform.position.y; if (Is() != "sound") { hurt++; falls.Add($"{top - y:0.0}"); Check(top - y > BodyRules.Hard, $"hurt by a walk, {top - y:0.0} m below"); Sound(); break; } top = Mathf.Max(top - 0.01f, y); }
            }
        }
        Console.WriteLine($"  {walked} walks of 8 s with a jump now and then, straight on whatever comes: hurt in {hurt} ({string.Join(" ", falls)} m)");
    }

    static float Leak(float most, float walks = 99f)
    {
        Controls.PeeDown = true; Press(false); Controls.PeeDown = false; float t = 0f; int off = 0; for (; t < most && off < 6; t += Dt) { Press(false, false, t > walks ? new Vector2(0f, 1f) : default); off = Act == BodyAct.Pee || Act == BodyAct.PeeEnd ? 0 : off + 1; }
        return t;
    }
}
