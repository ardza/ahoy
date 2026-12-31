// Taking things off the raft and using them, by the real captain and the real buttons, alone. "PaddleTests use".
using System;
using System.Linq;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

static partial class Program
{
    static bool _useWas, _throwOnce, _dropOnce;
    static void Press(bool use, bool grab = false, Vector2 stick = default) { Controls.UseDown = use && !_useWas; Controls.UseHeld = _useWas = use; Controls.DropDown = _dropOnce; _dropOnce = false; Frame(grab, stick); Controls.UseDown = false; }
    static void Rest(int n) { for (int i = 0; i < n; i++) Press(false); }
    static ItemObject Thing(string id) => ItemSpawner.Live.FirstOrDefault(x => x != null && x.Def.Id == id && x.gameObject.activeInHierarchy);
    static bool InHands(string id) => CaptainHands.Own.Has(Thing(id));
    static SeaBody Body => Sea.Leg.Voyage.Body;
    static void Stand(float x, float z, float yaw) { Me.Teleport(Boat.TransformPoint(new Vector3(x, 0.03f, z)), Boat.eulerAngles.y + yaw); Me.Rig.Yaw = Mathf.Repeat(Boat.eulerAngles.y + yaw, 360f); Rest(6); Me.Rig.Yaw = Mathf.Repeat(Boat.eulerAngles.y + yaw, 360f); Rest(2); }
    static void Tap() { Press(true); Press(true); Press(false); }
    static void Drop() { _dropOnce = true; Press(false); Rest(3); }

    static readonly string[] Useful = { "water", "hardtack", "limes", "rum", "lantern", "spyglass", "hammer", "cutlass", "saw" };
    static LegMore _more = LegMore.None; static string[] _mates = new string[0];
    static void Aboard(uint seed, params string[] haul)
    {
        if (Run.State != RunState.Title) { Run.RequestTitle(); Rest(2); }
        foreach (var id in haul) Raft.Current.Take(ItemSpawner.Live.First(x => x != null && x.Def.Id == id));
        foreach (var f in RunDirector.Current.GetComponentsInChildren<CrewFigure>(true)) if (_mates.Contains(f.Mind.Id)) f.Mind.PutAboard(CrewRig.Current.World);
        var left = ItemCatalog.All.Select(d => d.Id).Where(i => !haul.Contains(i));
        typeof(RunDirector).GetMethod("Cast", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(RunDirector.Current, new object[] { LegSea.Lead(seed, haul, left, _mates, _more) });
        Ground.Boards = Raft.Current.GetComponentInChildren<BoxCollider>(); Rest(40);
    }

    static void Using_()
    {
        Dt = 1 / 60f; Using.Enabled = false; Aboard(4, Useful); Stand(0f, -1.1f, 0f);
        Check(!(Me.Focus is CaptainReach.Pickup), "switched off: nothing to take off the raft"); Tap(); Check(Me.UseWords == "", "switched off: no prompt");

        Using.Enabled = true;
        foreach (float dt in new[] { 1 / 60f, 1 / 30f, 1 / 144f })
        {
            Dt = dt; string at = $"{1 / dt:0}/s: "; Aboard(4, Useful);

            // Everything aboard can be had by walking round and looking at it.
            foreach (var id in Useful)
            {
                var it = Thing(id); bool seen = false;
                for (int k = 0; k < 24 && !seen; k++)
                {
                    float a = k * 15f * Mathf.Deg2Rad; var p = Boat.InverseTransformPoint(it.transform.position); var from = new Vector3(Mathf.Clamp(p.x + Mathf.Sin(a) * 0.9f, -1.5f, 1.5f), 0f, Mathf.Clamp(p.z + Mathf.Cos(a) * 0.9f, -1.2f, 1.2f)); var way = p - from;
                    Stand(from.x, from.z, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg); for (int j = 0; j < 12 && !seen; j++) { Me.Rig.Pitch = -5f + j * 6f; Press(false); Press(false); seen = Me.FocusItem == it; }
                }
                Check(seen, at + id + " can be picked out of the pile"); if (!seen) continue;
                Press(false, true); Press(false); Rest(3); Check(InHands(id) && !it.Aboard, $"{at}{id}: one tap of Grab takes it"); Check(it.GetComponentInChildren<Collider>(true) != null, at + id + " has its collider");
                Rest(20); Drop(); Rest(30); Check(it.Aboard && !it.Held, $"{at}{id}: dropped, it is on the raft again");
            }

            // At the edge over cargo: Throw paddles and takes nothing.
            int over = 0; foreach (var e in Edges) foreach (float view in new[] { 0f, 90f, 180f, 270f })
                { Stand(e.At.x, e.At.z, view); if (Me.FocusItem != null) over++; for (float t = 0f; t < 0.6f; t += dt) Row(true); Check(Me.Paddling, $"{at}{e.Name}, view {view:0}: holding Throw paddles"); Check(CaptainHands.Own.Count == 0, at + "and takes nothing"); Row(false); Rest(20); }
            Check(over > 0, at + "some of them were over cargo");

            // Eating: six, four, eight, four, and what is left stays with the thing.
            Get("hardtack"); Body.Food = 0.99f; Rest(3); Check(Me.UseWords == "", at + "full: no prompt"); Tap(); Rest(5); Check(!Captain.Eating && Left("hardtack") == 6, at + "full: nothing is eaten");
            Body.Food = 0.3f; Rest(3); Check(Me.UseWords == "Eat", at + "the prompt says Eat"); Tap(); Check(Me.Act == BodyAct.Eat, at + "seen eating"); Rest((int)(2f / dt)); Check(Left("hardtack") == 5, $"{at}one gone, {Left("hardtack")} left"); Check(Body.Food > 0.75f, $"{at}it feeds, {Body.Food:0.00}");
            Drop(); Rest(30); Check(Thing("hardtack").Aboard && Left("hardtack") == 5, $"{at}put back on the raft it is still {Left("hardtack")}"); Get("hardtack"); Check(Left("hardtack") == 5, $"{at}and taken up again, {Left("hardtack")}");
            for (int i = 0; i < 5; i++) { Body.Food = 0.3f; Rest(2); Tap(); Rest((int)(2f / dt)); } Check(Thing("hardtack") == null && CaptainHands.Own.Count == 0, at + "the empty tin is gone, and out of the hand"); Check(Left("hardtack") == 0, at + "nothing left in it");

            // The cask stays, empty. Rum hardly wets.
            Get("water"); for (int i = 0; i < 8; i++) { Body.Water = 0.2f; Rest(2); Check(Me.UseWords == "Drink", at + "the prompt says Drink"); Tap(); Rest((int)(2f / dt)); } Check(InHands("water") && Left("water") == 0, at + "eight drinks, and the cask is still there"); Body.Water = 0.2f; Rest(2); Check(Me.UseWords == "", at + "empty: no prompt");
            Drop(); Rest(20); Get("rum"); Body.Water = 0.2f; Rest(2); Tap(); Rest((int)(2f / dt)); Check(Body.Water > 0.2f && Body.Water < 0.3f && Left("rum") == 3, $"{at}a swig of rum: {Body.Water:0.00}, {Left("rum")} left");
            Drop(); Rest(20); Get("limes"); Body.Food = 0.7f; Rest(2); Check(Me.UseWords == "", at + "in a pocket and not hungry: no prompt"); Tap(); Rest(5); Check(Left("limes") == 4, at + "and nothing is eaten by mistake"); Body.Food = 0.35f; Rest(2); Check(Me.UseWords == "Eat", at + "hungry: Eat"); Tap(); Rest((int)(2f / dt)); Check(Left("limes") == 3, at + "one lime gone"); Drop(); Rest(20);

            // Lantern.
            Get("lantern"); var lamp = Thing("lantern"); bool was = lamp.Lit; Check(was && Me.UseWords == "Put out", at + "it burns, and the prompt says so"); Tap(); Rest(2); Check(!lamp.Lit && !lamp.GetComponentInChildren<Light>(true).enabled && Me.UseWords == "Light", at + "out"); Drop(); Rest(30); Check(!lamp.Lit, at + "put down it stays out"); Get("lantern"); Tap(); Rest(2); Check(lamp.Lit && lamp.GetComponentInChildren<Light>(true).enabled, at + "lit again");

            // Spyglass with the lantern in hand: held it looks, tapped it is the lantern.
            Get("spyglass"); Rest(5); for (float t = 0f; t < 1f; t += dt) Press(true, false, new Vector2(0f, 1f)); Check(Me.GlassUp && Me.Act == BodyAct.Spy, at + "held, it is at the eye"); Check(lamp.Lit, at + "and the lantern burns on"); Check(Me.Rig.Lens.fieldOfView < 14f, $"{at}zoomed, {Me.Rig.Lens.fieldOfView:0}"); Check(Flat(Me.Velocity) < 0.8f, at + "standing still"); Check(Me.GlassDark < 0.01f, at + "clear");
            Press(false); Rest((int)(0.5f / dt)); Check(!Me.GlassUp && Me.GlassDark < 0.01f && Me.Rig.Lens.fieldOfView > 40f, at + "let go, it is down"); Tap(); Rest(2); Check(!lamp.Lit, at + "a tap is still the lantern"); 
            for (float t = 0f; t < 0.6f; t += dt) Press(true); Check(Me.GlassUp, at + "up"); Run.RequestTitle(); for (int i = 0; i < 30; i++) Press(true); Check(!Me.GlassUp, at + "down at the menu"); Press(false);
        }
        CargoButton();
        Stores();
        Filling();
        Striking();
        Blow();
        Using.Enabled = false; Dt = 1 / 60f;

        void Get(string id) { Thing(id); Using.Cargo = true; Check(Me.TakeFromRaft(Thing(id)), id + " comes off the raft"); Using.Cargo = false; Rest(3); Check(InHands(id), id + " is in hand"); }
        int Left(string id) => Sea.State.Left(id);
    }

    /// Tab: nothing else moves while it is open, it shuts for good reasons, and what has to make way goes onto the raft.
    static void CargoButton()
    {
        Dt = 1 / 60f; Aboard(4, "keg", "hammer", "saw", "cutlass", "lantern", "limes"); Stand(0f, 0.2f, 0f);
        void Tab(bool on, bool grab = false) { Controls.CargoHeld = on; Press(false, grab); Controls.CargoHeld = on; }
        Tab(true); Check(!Me.CargoOpen, "Tab does nothing while it is switched off"); Tab(false); Using.Cargo = true;
        Tab(true); Check(Me.CargoOpen && !Me.CargoCancelled, "Tab opens it"); float yaw = Me.Rig.Yaw;
        for (int i = 0; i < 30; i++) { Controls.Look = new Vector2(30f, 5f); Tab(true, true); Controls.Look = Vector2.zero; } Check(Mathf.Abs(Mathf.DeltaAngle(yaw, Me.Rig.Yaw)) < 0.5f, $"the camera stays put, {yaw:0} {Me.Rig.Yaw:0}"); Check(CaptainHands.Own.Count == 0 && !Me.Paddling, "Grab waits");
        Tab(false); Check(!Me.CargoOpen && !Me.CargoCancelled, "let go, it is shut, and not cancelled"); Rest(20);
        Tab(true); Me.CancelCargo(); Tab(true); Check(!Me.CargoOpen && Me.CargoCancelled, "shut by something else, it says so and stays shut"); Tab(false); Tab(true); Check(Me.CargoOpen, "and opens at the next press"); Tab(false);
        // Hands full, both ways, over and over: nobody ends up with nothing, and nothing with nobody.
        var names = new[] { "hammer", "saw", "cutlass", "keg", "lantern", "limes", "keg", "saw", "hammer" };
        foreach (var id in names)
        {
            Tab(true); Tab(false); Check(Me.TakeFromRaft(Thing(id)) || InHands(id), id + " is taken"); Rest(20); Check(InHands(id) && !Thing(id).Aboard, id + " is in hand");
            foreach (var other in names.Distinct()) { var o = Thing(other); Check(o != null && o.Held != o.Aboard, $"after {id}: {other} is in the hands or on the raft, held {o?.Held} aboard {o?.Aboard}"); }
        }
        Check(!Me.TakeFromRaft(null) && !Me.TakeFromRaft(Thing("hammer")) , "what isn't on the raft can't be had");
        Tab(true); Run.RequestTitle(); Tab(true); Rest(3); Check(!Me.CargoOpen, "shut at the menu"); Tab(false); Using.Cargo = false;
    }

    /// Hungry or thirsty beside the stores, Grab eats and drinks as before, and nobody ends up with the cask in their arms instead. Fed, it takes the thing.
    static void Stores()
    {
        Dt = 1 / 60f; Aboard(4, "hardtack", "water", "keg", "hammer");
        foreach (var (id, what) in new[] { ("hardtack", "Eat"), ("water", "Drink") })
            for (int k = 0; k < 8; k++)
            {
                var it = Thing(id); var p = Boat.InverseTransformPoint(it.transform.position); float a = k * 45f * Mathf.Deg2Rad; var from = new Vector3(Mathf.Clamp(p.x + Mathf.Sin(a) * 0.8f, -1.4f, 1.4f), 0f, Mathf.Clamp(p.z + Mathf.Cos(a) * 0.8f, -1.1f, 1.1f)); var way = p - from;
                foreach (bool wants in new[] { true, false })
                {
                    Body.Food = Body.Water = wants ? 0.3f : 1f; Stand(from.x, from.z, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg); Me.Rig.Pitch = 25f; Rest(6);
                    if (wants) Check(Me.Focus?.Prompt == what || Me.FocusItem != null && Me.FocusItem != it, $"wanting, at the {id} from {k * 45}: {Me.Focus?.Prompt ?? "nothing"}"); else Check(Me.Focus?.Prompt != what, $"not wanting, no {what}");
                }
            }
    }

    /// An empty cask in the arms is filled at a spring. Nobody drinks by it, and a full one is refused.
    static void Filling()
    {
        Aboard(4, "water", "keg"); var v = Sea.Leg.Voyage; int n = -1; for (int i = 0; i < Sea.State.SpotCount; i++) if (Sea.Plan.Shape.Spots[Sea.Plan.Spots[i]].Kind == SpotKind.Spring) n = i; if (!Check(n >= 0, "there is a spring")) return;
        Using.Cargo = true; Check(Me.TakeFromRaft(Thing("water")), "the cask in the arms"); Using.Cargo = false; Rest(3); LegAsk Fill() => new LegAsk { Deed = LegDeed.Spot, Which = (byte)(n | 1 << 4) };
        Check(!Sea.Leg.Do(Fill(), 0), "a full cask is not filled"); for (int i = 0; i < 8; i++) { Body.Water = 0.5f; Tap(); Rest(120); } Check(Sea.State.Left("water") == 0, "emptied"); Body.Water = 0.5f; Check(Sea.Leg.Do(Fill(), 0), "filled at the spring"); Rest(90); Check(Sea.State.Left("water") == 8, $"eight again, {Sea.State.Left("water")}"); Check(Body.Water < 0.51f, "and nobody has drunk");
    }

    /// Striking by the real button: once for each press, with the right thing, and nothing else of Use gets lost by it.
    static void Striking()
    {
        var blows = new System.Collections.Generic.List<string>(); bool threat = false, hits = false; float pressed = 0f, clock = 0f, late = 0f;
        void Step(bool use) { if (use && !_useWas) pressed = clock; Press(use); clock += Dt; } void Hit() { Step(true); Step(true); Step(false); }  void For(float s) { for (float t = 0f; t < s; t += Dt) Step(false); }
        foreach (float dt in new[] { 1 / 60f, 1 / 30f, 1 / 144f })
        {
            Dt = dt; string at = $"{1 / dt:0}/s: "; Aboard(4, "cutlass", "harpoon", "oar", "shovel", "lantern", "spyglass", "hammer", "hardtack"); Stand(0f, 0.2f, 0f);
            Swing.Threat = () => threat; Swing.Struck = (i, from, way) => { blows.Add(i == null ? "boot" : i.Def.Id); late = clock - pressed; Check((from - Me.transform.position).magnitude < 0.01f && Flat(way) > 0.99f, at + "from where they stand"); return hits; };
            void Take(string id) { while (CaptainHands.Own.Active != null) { Drop(); Rest(25); } Get(id); Rest(20); blows.Clear(); threat = hits = false; }
            void Get(string id) { Using.Cargo = true; Check(Me.TakeFromRaft(Thing(id)), at + id + " in hand"); Using.Cargo = false; }

            Swing.Enabled = false; Take("cutlass"); threat = true; Hit(); For(0.6f); Check(blows.Count == 0 && Me.UseWords == "", at + "switched off, nothing"); Swing.Enabled = true;
            foreach (var id in new[] { "cutlass", "harpoon", "oar", "shovel" })
            {
                Take(id); Rest(2); Check(Me.UseWords == "Swing", $"{at}{id}: the prompt is {Me.UseWords}"); Hit(); Check(Me.Act == BodyAct.Strike, at + id + ": seen striking"); For(0.6f);
                Check(blows.Count == 1 && blows[0] == id, $"{at}{id}: one blow, {string.Join(" ", blows)}"); Check(late > 0.14f && late < 0.15f + dt * 1.6f, $"{at}{id}: lands {late:0.000} s after the press"); Check(Me.Act == BodyAct.Move && InHands(id), at + id + ": and is still in hand");
            }
            Take("hammer"); Hit(); For(0.6f); Check(blows.Count == 0, at + "a hammer doesn't swing at nothing"); threat = true; Hit(); For(0.6f); Check(blows.Count == 1 && blows[0] == "hammer", at + "but does when there is something to hit");
            Take("harpoon"); threat = true; Hit(); For(1.4f); Hit(); For(0.4f); Check(blows.Count == 1, at + "a harpoon that missed isn't ready again yet"); For(0.3f); Hit(); For(0.6f); Check(blows.Count == 2, at + "and then it is"); hits = true; For(1.8f); Hit(); For(0.5f); Hit(); For(0.5f); Check(blows.Count == 4, $"{at}one that hit is ready at once, {blows.Count}");
            while (CaptainHands.Own.Active != null) { Drop(); Rest(25); } blows.Clear(); Hit(); For(0.6f); Check(blows.Count == 1 && blows[0] == "boot", at + "empty hands: a boot"); threat = false; Hit(); For(0.6f); Check(blows.Count == 1, at + "and no kicking at nothing");

            // Cutlass and lantern: the newer one answers, and when something comes it is the blade.
            Take("cutlass"); Get("lantern"); Rest(20); var lamp = Thing("lantern"); bool lit = lamp.Lit; Hit(); For(0.6f); Check(blows.Count == 0 && lamp.Lit != lit, at + "the lantern in hand is the lantern"); threat = true; lit = lamp.Lit; Hit(); For(0.6f); Check(blows.Count == 1 && blows[0] == "cutlass" && lamp.Lit == lit, at + "when something comes it is the blade");
            // Food in hand when it comes; and mid-bite.
            Take("hardtack"); Body.Food = 0.3f; Rest(2); Tap(); Check(Captain.Eating, at + "eating"); threat = true; Hit(); For(0.6f); Check(blows.Count == 1 && !Captain.Eating, at + "a meal doesn't stand in the way");
            // The spyglass comes down for it.
            Take("spyglass"); for (float t = 0f; t < 0.6f; t += dt) Step(true); Check(Me.GlassUp, at + "looking"); threat = true; Step(true); Step(true); Step(false); For(0.5f); Check(!Me.GlassUp && blows.Count == 0, at + "the glass comes down, and that is no blow"); Hit(); For(0.6f); Check(blows.Count == 1, at + "the next press is");
            // Dropped in the middle of it, and the menu in the middle of it.
            Take("cutlass"); Step(true); Drop(); For(0.5f); Check(blows.Count == 0 || blows[0] == "cutlass", at + "let go in the middle"); Take("cutlass"); Step(true); Run.RequestTitle(); For(0.6f); Check(blows.Count == 0, at + "nothing lands at the menu");
        }
        Swing.Enabled = false; Swing.Threat = null; Swing.Struck = null; Dt = 1 / 60f;
    }

    /// What a blow looks like, measured: the hands stay on the thing, and at the contact its tip is out in front and lower than it was drawn back.
    static void Blow()
    {
        Dt = 1 / 120f; Aboard(4, "cutlass", "harpoon", "oar", "shovel", "hammer"); Stand(0f, 0.2f, 0f); Swing.Enabled = true; Swing.Threat = () => true; Swing.Struck = (i, a, b) => false; var body = (ICaptainBody)typeof(Captain).GetField("_body", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(Me);
        foreach (var id in new[] { "cutlass", "harpoon", "oar", "shovel", "hammer" })
        {
            while (CaptainHands.Own.Active != null) { Drop(); Rest(50); } Using.Cargo = true; Me.TakeFromRaft(Thing(id)); Using.Cargo = false; Rest(60); var it = Thing(id); bool both = CaptainHands.Own.TwoHanded; float half = it.Def.Bounds.z * 0.5f;
            Vector3 In(Vector3 w) => Me.transform.InverseTransformPoint(w); Vector3 Tip() => In(it.transform.TransformPoint(new Vector3(0f, 0f, half))); Vector3 Hands() => both ? (body.HandR.position + body.HandL.position) * 0.5f : body.HandR.position;
            float rest = (it.transform.position - Hands()).magnitude, worst = 0f, high = -9f, step = 0f; var before = Tip(); var start = before; Vector3 hit = default; Press(true);
            for (float t = Dt; t < 0.9f; t += Dt) { Press(false); var now = Tip(); step = Mathf.Max(step, (now - before).magnitude / Dt); before = now; worst = Mathf.Max(worst, Mathf.Abs((it.transform.position - Hands()).magnitude - rest)); if (t < 0.1f) high = Mathf.Max(high, now.y); if (t < 0.155f) hit = now; }
            Console.WriteLine($"{id}: tip {start.z:0.00} m ahead at {start.y:0.00}, drawn to {high:0.00}, lands {hit.z:0.00} ahead at {hit.y:0.00}; {worst:0.00} m off the hands at worst; {step:0} m/s at most");
            Check(worst < 0.12f, $"{id}: comes away from the hands by {worst:0.00} m"); Check(hit.z > start.z + 0.1f || hit.z > 0.9f, $"{id}: the tip is no further out, {start.z:0.00} to {hit.z:0.00}"); Check(hit.y > -0.05f, $"{id}: lands {hit.y:0.00} under the boards"); Check(hit.y < high, $"{id}: doesn't come down"); Check((Tip() - start).magnitude < 0.05f, id + ": not back where it was");
        }
        Swing.Enabled = false; Swing.Threat = null; Swing.Struck = null; Dt = 1 / 60f;
    }
}
