// Fishing by the real captain and the real buttons, alone. "PaddleTests fish".
using System;
using System.Linq;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

static partial class Program
{
    static T Field<T>(object of, string name) => (T)of.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(of);
    static FishShow Pole => Field<FishShow>(Me, "_fishShow");
    static void Wait(float seconds, bool use = false, Vector2 stick = default) { for (float t = 0f; t < seconds; t += Dt) Press(use, false, stick); }
    static void CastOut(float drawn) { Wait(drawn, true); Press(false); for (int i = 0; i < 400 && Me.Rod == Captain.RodState.Flying; i++) Press(false); }
    static ItemObject InHand => Me.Held.Count == 0 ? null : ItemSpawner.Live.FirstOrDefault(i => i != null && i.Held && !i.Aboard && ItemCatalog.FishSlot(i.Number) >= 0);
    static ItemObject Numbered(int n) => ItemSpawner.Live.FirstOrDefault(i => i != null && i.Number == n && i.gameObject.activeInHierarchy);

    /// Plays it as somebody does who has got the hang of it: strikes at the bite, pulls at rest, gives line and leans while it runs. True: landed.
    static bool PlayIt(string at, float late = 0.2f)
    {
        float bit = 0f, ran = 0f, worst = 0f, jump = 0f; var was = Me.Float; bool fought = false, seen = true;
        for (float t = 0f; t < 120f; t += Dt)
        {
            var l = Me.Line; if (Me.Rod != Captain.RodState.Line) return Me.Rod == Captain.RodState.Show;
            bit = l.Phase == FishPhase.Bite ? bit + Dt : 0f; ran = l.Running ? ran + Dt : Mathf.Max(0f, ran - Dt); bool use = l.Phase == FishPhase.Bite ? bit > late : l.Phase == FishPhase.Fight && !l.Running;
            Press(use, false, l.Phase == FishPhase.Fight && l.Running ? new Vector2(-l.Side, 0f) : default);
            if (l.Phase == FishPhase.Fight) { if (fought) jump = Mathf.Max(jump, (Me.Float - was).magnitude / Dt); fought = true; seen &= Pole.FishSeen; } was = Me.Float; worst = Mathf.Max(worst, Me.Velocity.magnitude);
            if (Me.Rod == Captain.RodState.Show) { Check(jump < 14f, $"{at}the fish on the line jumps, {jump:0.0} m/s"); Check(seen, at + "the fish is out of sight in the fight"); Check(worst < 1.5f, $"{at}the captain wanders off, {worst:0.0} m/s"); return true; }
        }
        Check(false, at + "it never ends"); return false;
    }

    static void Fishing_()
    {
        Dt = 1 / 60f; Using.Enabled = true; Using.Cargo = false; Fishing.Enabled = false; Fishing.Bare = false; Aboard(4, Useful); Stand(0f, 1f, 0f);
        Check(Me.UseWords == "", "switched off: no prompt, " + Me.UseWords); Wait(1f, true); Check(Me.Rod == Captain.RodState.Away && Pole == null, "switched off: nothing");
        Fishing.Enabled = Fishing.Bare = true; int landed = 0, casts = 0;
        foreach (float dt in new[] { 1 / 60f, 1 / 30f, 1 / 144f })
        {
            Dt = dt; string at = $"{1 / dt:0}/s: "; Aboard(4, Useful); Stand(0f, 1f, 0f); Check(Me.UseWords == "Hold to cast", $"{at}at the start, the prompt: {Me.UseWords}; {Field<string>(Me, "_fishWords")}, {Me.Act}, {Me.Focus}");

            // How far it goes, and the way they look.
            float near = 0f; foreach (float held in new[] { 0.05f, 2f })
            {
                Stand(0f, 1f, 0f); var way = Me.Rig.Heading * Vector3.forward; var from = Me.transform.position; CastOut(held); var d = Me.Float - from; d.y = 0f; Check(Me.Rod == Captain.RodState.Line, at + "the float is out"); Check(Vector3.Angle(d, way) < 6f, $"{at}cast {Vector3.Angle(d, way):0} degrees off");
                if (held < 1f) near = d.magnitude; else Check(near < 5f && d.magnitude > 12.5f, $"{at}short {near:0.0} m, long {d.magnitude:0.0} m"); Rest(1); Check(Me.UseWords == "Wind in", at + "the prompt: " + Me.UseWords); Tap(); Check(Me.Rod == Captain.RodState.Away, at + "wound in");
            }
            // Jump, Drop, walking off and a fresh start all let it go.
            foreach (var how in new[] { "jump", "drop", "walk", "title" })
            {
                if (how == "title") Aboard(4, Useful); Stand(0f, 1f, 0f); CastOut(0.5f); Check(Me.Rod == Captain.RodState.Line, at + how + ": out"); if (how == "jump") { Controls.JumpDown = true; Press(false); Controls.JumpDown = false; } else if (how == "drop") Drop(); else if (how == "walk") Wait(0.6f, false, new Vector2(0f, -1f)); else Run.RequestTitle();
                Rest(4); Check(Me.Rod == Captain.RodState.Away, at + how + " ends it"); Rest(60); if (Me.Rod == Captain.RodState.Away) Check(!Pole.Out, at + how + ": and the pole is put away");
            }
            // Something in the hand: that is what Use is for.
            Aboard(4, Useful); Stand(0f, 1f, 0f); Using.Cargo = true; Me.TakeFromRaft(Thing("lantern")); Using.Cargo = false; Rest(3); Check(Me.UseWords == "Put out", at + "with the lantern: " + Me.UseWords); Tap(); Check(Me.Rod == Captain.RodState.Away, at + "no pole with a lantern in hand"); Drop();
            // Something comes: the line is let go, and it is a blow.
            Stand(0f, 1f, 0f); CastOut(0.5f); Swing.Enabled = true; bool threat = true; int blows = 0; Swing.Threat = () => threat; Swing.Struck = (i, a, b) => { blows++; return true; }; Press(false); Check(Me.Rod == Captain.RodState.Away, at + "the shark ends it"); Press(true); Wait(0.4f); Check(blows == 1, at + "and Use strikes"); threat = false; Swing.Enabled = false; Swing.Threat = null; Swing.Struck = null;

            // From the raft.
            for (int i = 0; i < 6; i++) { Stand(0f, 1f, 0f); CastOut(0.2f + 0.2f * i); casts++; if (!PlayIt($"{at}raft {i}: ")) continue; landed++; Check(Me.Line.Kind != FishKind.Tunny, at + "a tunny"); Wait(2.2f); Check(Me.Rod == Captain.RodState.Away && InHand != null && InHand.Def.Id == "fish_" + Me.Line.Kind.ToString().ToLower(), $"{at}raft {i}: shown, and in the hand: {InHand?.Def.Id}, {Me.Line.Kind}"); Drop(); Rest(5); }
            // Never pressing loses it, and it can be cast again.
            Stand(0f, 1f, 0f); CastOut(0.5f); for (float t = 0f; t < 40f && Me.Rod == Captain.RodState.Line; t += dt) Press(false); Check(Me.Rod == Captain.RodState.Away && Me.Line.Why == FishLost.Late, $"{at}never struck: {Me.Line.Phase} {Me.Line.Why}"); Rest(5); Check(Me.UseWords == "Hold to cast", at + "and again");
        }
        Beach(ref landed, ref casts); Hands_(); Clips_(); Tackle(); _more = LegMore.None;
        Check(landed >= casts * 0.85f, $"lands {landed} of {casts}"); Console.WriteLine($"landed {landed} of {casts}"); Fishing.Enabled = Fishing.Bare = Using.Enabled = false; Dt = 1 / 60f;
    }

    /// From the sand, all round the island: out to sea there is something to cast into, inland there is not.
    static void Beach(ref int landed, ref int casts)
    {
        Dt = 1 / 60f; int stood = 0; foreach (uint seed in new uint[] { 4, 9 })
        {
            Aboard(seed, Useful); var isle = Sea.Island.transform; var shape = Sea.Plan.Shape;
            for (int k = 0; k < 12; k++)
            {
                float a = k * 30f * Mathf.Deg2Rad, r = shape.Extent; while (r > 5f && shape.Height(Mathf.Sin(a) * r, Mathf.Cos(a) * r) < 0.15f) r -= 0.25f; if (r <= 5f) continue;
                var p = isle.TransformPoint(new Vector3(Mathf.Sin(a) * r, shape.Height(Mathf.Sin(a) * r, Mathf.Cos(a) * r) + 0.05f, Mathf.Cos(a) * r)); float yaw = isle.eulerAngles.y + k * 30f; Me.Teleport(p, yaw); Me.Rig.Yaw = Mathf.Repeat(yaw, 360f); Rest(20); Me.Rig.Yaw = Mathf.Repeat(yaw, 360f); Rest(2);
                if (Me.UseWords != "Hold to cast") continue; stood++; CastOut(1.2f); string at = $"beach {seed}, {k * 30}: "; Check(Me.Rod == Captain.RodState.Line, at + "the float is out"); if (Me.Line.Kind == FishKind.None) { Tap(); Check(Me.Rod == Captain.RodState.Away, at + "wound in off the sand"); continue; }
                if (k % 3 != 0) { Tap(); continue; } casts++; if (PlayIt(at)) landed++; Wait(2.3f); if (InHand != null) { Drop(); Rest(5); }
            }
            var mid = isle.TransformPoint(new Vector3(0f, shape.Height(0f, 0f) + 0.05f, 0f)); Me.Teleport(mid, 0f); Rest(20); Check(Me.UseWords != "Hold to cast", "in the middle of the island: " + Me.UseWords);
        }
        Check(stood >= 12, $"somewhere to fish from in {stood} of 24 places"); Console.WriteLine($"beach: fish from {stood} of 24 places");
    }

    /// With what the game asks for: hooks and a branch, a pole of the two, and a fish that is eaten. And where they lie, on many islands.
    static void Tackle()
    {
        Dt = 1 / 60f; Fishing.Bare = false; _more = LegMore.WashedUp; float hooksFar = 0f, branchFar = 0f, nearest = 0f; int islands = 0;
        for (uint seed = 1; seed <= 24; seed++)
        {
            Aboard(seed, Useful); for (int i = 0; i < 900 && Numbered(ItemCatalog.HooksNumber) == null; i++) Rest(1); var land = Sea.Island.transform; var sh = Sea.Leg.Shore; var hooks = Numbered(ItemCatalog.HooksNumber); Check(hooks != null, $"island {seed}: hooks to be had"); if (hooks == null) continue; islands++;
            var start = land.TransformPoint(new Vector3(Sea.Plan.Shape.Landing.x, 0f, Sea.Plan.Shape.Landing.y)); float Far(ItemObject i) { var d = i.transform.position - start; d.y = 0f; return d.magnitude; }
            if (!hooks.Aboard) hooksFar = Mathf.Max(hooksFar, Far(hooks)); float close = 1e9f;
            for (int k = 0; k < ItemCatalog.Branches; k++) { var b = Numbered(ItemCatalog.FirstBranch + k); Check(b != null, $"island {seed}: branch {k}"); if (b == null) continue; var l = land.InverseTransformPoint(b.transform.position); Check(sh.Reached(l.x, l.z), $"island {seed}: branch {k} can be walked to"); Check(Mathf.Abs(l.y - Sea.Plan.Shape.Height(l.x, l.z)) < 0.6f, $"island {seed}: branch {k} lies {l.y - Sea.Plan.Shape.Height(l.x, l.z):0.0} m off the ground"); close = Mathf.Min(close, Far(b)); branchFar = Mathf.Max(branchFar, Far(b)); }
            nearest = Mathf.Max(nearest, close);
        }
        Console.WriteLine($"{islands} islands: hooks at most {hooksFar:0} m from the landing, the nearest branch at most {nearest:0} m, the furthest {branchFar:0} m");
        Aboard(4, Useful); for (int i = 0; i < 900 && Numbered(ItemCatalog.HooksNumber) == null; i++) Rest(1); Stand(0f, 1f, 0f); Rest(5); Check(Me.UseWords == "", "no pole, no fishing: " + Me.UseWords); var h = Numbered(ItemCatalog.HooksNumber); var br = Numbered(ItemCatalog.FirstBranch); var hands = Field<CaptainHands>(Me, "_hands");
        hands.Take(br); Rest(3); Check(!Me.UseWords.StartsWith("Make"), "a branch alone: " + Me.UseWords); if (h.Aboard) Me.TakeFromRaft(h); else hands.Take(h); Rest(3); Check(Me.UseWords.StartsWith("Make"), "with hooks and a branch: " + Me.UseWords); Tap(); Wait(3f); var pole = Numbered(ItemCatalog.PoleNumber); Check(pole != null && pole.Held, $"a pole in the hands, {pole != null}");
        Check(Numbered(ItemCatalog.HooksNumber) == null && Numbered(ItemCatalog.FirstBranch) == null, "and the two it was made of are gone"); Rest(5); Check(Me.UseWords == "Hold to cast", "with the pole: " + Me.UseWords);
        bool got = false; for (int i = 0; i < 4 && !got; i++) { CastOut(0.8f); Check(Me.Rod == Captain.RodState.Line, "cast with the pole"); got = PlayIt("with the pole: "); Wait(2.3f); } Check(got, "something caught with it"); var fish = InHand; Check(fish != null, "a fish in the hand"); if (fish == null) return;
        Sea.Leg.Voyage.Body.Food = 0.2f; Rest(3); Check(Me.UseWords.StartsWith("Eat"), "the fish: " + Me.UseWords); int n = fish.Number; Tap(); Wait(4f); Check(Sea.Leg.Voyage.Body.Food > 0.22f, $"it feeds, {Sea.Leg.Voyage.Body.Food:0.00}"); Console.WriteLine($"a {ItemCatalog.Get(ItemCatalog.Tackle[n - ItemCatalog.HooksNumber].Id).Name}, eaten raw: food from 0.20 to {Sea.Leg.Voyage.Body.Food:0.00}");
    }

    /// The body's own clips: the right one at the right moment, none cut short or jumped into, the pole on the bone and the fish in the hand.
    static void Clips_()
    {
        Dt = 1 / 60f; CaptainStandIn.Clips = true; Aboard(4, Useful); Stand(0f, 1f, 0f); Rest(60); var body = (CaptainStandIn)Field<ICaptainBody>(Me, "_body"); var order = new System.Collections.Generic.List<FishClip>(); FishClip was = FishClip.None; float at = 0f, off = 0f, turn = 0f, left = -1f, handed = 9f; bool lead = false;
        void Look()
        {
            var p = Pole; if (body.Now != was) { if (body.Now != FishClip.None) order.Add(body.Now); bool chained = was == FishClip.Draw && body.Now == FishClip.Hold || was == FishClip.Cast && body.Now == FishClip.Wait || was == FishClip.Strike && body.Now == FishClip.Pull; if (chained) Check(body.At < 2.1f * Dt, $"{was} runs on into {body.Now}, {body.At:0.00} s in"); was = body.Now; at = body.At; }
            else if (was != FishClip.None) { Check(Mathf.Abs(body.At - at - Dt) < 0.002f, $"{was} jumps from {at:0.00} to {body.At:0.00}"); at = body.At; }
            if (p == null || !p.Out || Me.Rod == Captain.RodState.Away) return;
            if (Me.Rod == Captain.RodState.Flying) { var f = Field<GameObject>(p, "_cork").transform.position; float far = (f - p.Tip).magnitude; if (left < 0f && far > 0.6f) left = Field<float>(Me, "_rodTime"); lead |= body.Now == FishClip.Cast; }
            if (Field<float>(p, "_onBone") >= 1f && body.Now != FishClip.ShowBig) { off = Mathf.Max(off, (p.GripRight - body.HandR.position).magnitude); }
            if (body.Now == FishClip.Show && body.At > 0.45f && body.At < 1.5f) { var fish = Field<GameObject[]>(p, "_fish")[(int)Me.Line.Kind]; handed = (fish.transform.position - body.HandL.position).magnitude; Check(fish.activeSelf && handed < 0.3f, $"the fish is {handed:0.00} m from the hand"); }
        }
        var heard = new System.Collections.Generic.List<string>(); var play = Sfx.PlayAt; Sfx.PlayAt = (id, where, v) => { heard.Add(id); Check(v > 0f && v <= 1f && !float.IsNaN(where.x + where.y + where.z), $"{id} at {where}, {v}"); play(id, where, v); };
        foreach (float drawn in new[] { 1.6f, 0.05f })
        {
            int told = Ahoy.Audio.Rod.Told[0];
            while (CaptainHands.Own.Count > 0) { Drop(); Rest(10); } order.Clear(); left = -1f; Stand(0f, 1f, 0f); Rest(30); heard.Clear(); for (float t = 0f; t < drawn; t += Dt) { Press(true); Look(); } Press(false); Look();
            for (int i = 0; i < 9000 && Me.Rod != Captain.RodState.Away; i++) { var l = Me.Line; bool on = Me.Rod == Captain.RodState.Line; Press(on && (l.Phase == FishPhase.Bite && l.Time > 0.2f || l.Phase == FishPhase.Fight && !l.Running), false, on && l.Running ? new Vector2(-l.Side, 0f) : default); Look(); }
            int N(string id) => heard.Count(x => x == id); Check(N("throw") == 1 && N("float_land") == 1 && N("float_under") == 1 && N("fish_out") == 1 && N("fish_flap") == 2 && N("line_snap") == 0 && N("splash_small") == 0 && N("drop") == 0, $"drawn {drawn}, heard: {string.Join(" ", heard)}"); Check(N("float_dip") >= 1 && N("float_dip") <= 8, $"{N("float_dip")} nibbles"); Check(Ahoy.Audio.Rod.Told[0] - told > 60, "the line is told of"); Console.WriteLine("heard: " + string.Join(" ", heard)); heard.Clear(); told = Ahoy.Audio.Rod.Told[0];
            Rest(30); Check(Ahoy.Audio.Rod.Told[0] == told, "a line that isn't out is told of"); heard.Clear(); Check(body.Now == FishClip.None, "the clips are over with the fishing: " + body.Now); string got = string.Join(" ", order), want = (drawn > 1f ? "Draw Hold " : "Draw ") + "Cast Wait Strike Pull Show"; Check(got == want, $"drawn {drawn}: {got}, wanted {want}"); Check(left > 0.19f && left < 0.4f, $"drawn {drawn}: the float leaves the tip after {left:0.00} s");
        }
        Console.WriteLine($"clips: the float leaves the tip {left:0.00} s after the button, the pole {off:0.000} m off the hand at most"); Check(off < 0.01f, "the pole is off the bone"); CaptainStandIn.Clips = false;
        // The line parts: never let go of. And a friend's, read off what is shown.
        while (CaptainHands.Own.Count > 0) { Drop(); Rest(10); } bool snapped = false;
        for (int go = 0; go < 6 && !snapped; go++)
        {
            Stand(0f, 1f, 0f); Rest(30); heard.Clear(); for (float t = 0f; t < 1.6f; t += Dt) Press(true); Press(false);
            for (int i = 0; i < 9000 && Me.Rod != Captain.RodState.Away; i++) { var l = Me.Line; bool on = Me.Rod == Captain.RodState.Line; Press(on && (l.Phase == FishPhase.Bite && l.Time > 0.2f || l.Phase == FishPhase.Fight)); }
            snapped = heard.Contains("line_snap"); Check(!snapped || heard.Count(x => x == "line_snap") == 1 && !heard.Contains("fish_out"), "parted: " + string.Join(" ", heard)); while (CaptainHands.Own.Count > 0) { Drop(); Rest(10); }
        }
        Check(snapped, "holding on through everything never parts the line"); Sfx.PlayAt = play;
    }

    /// Both hands on the pole, whatever it is doing, and nothing flies about.
    static void Hands_()
    {
        Dt = 1 / 120f; Aboard(4, Useful); Stand(0f, 1f, 0f); Rest(60); var body = Field<ICaptainBody>(Me, "_body"); float off = 0f, quick = 0f; string where = "", whips = ""; Vector3 tip = default; bool had = false; var arm = EatPose.Find(body.HandR);
        void Look(string when) { var p = Pole; if (p == null || !p.Out) { had = false; return; } if (Me.Rod == Captain.RodState.Away) return; float d = Mathf.Max((body.HandR.position - p.GripRight).magnitude, (body.HandL.position - p.GripLeft).magnitude); if (Field<float>(p, "_in") >= 1f && d > off) { off = d; where = when; } var t = Me.transform.InverseTransformPoint(p.Tip); if (had && (t - tip).magnitude / Dt > quick) { quick = (t - tip).magnitude / Dt; whips = when; } tip = t; had = true; Check(!float.IsNaN(p.Tip.x), "the tip is nowhere"); }
        for (int i = 0; i < 130; i++) { Press(true); Look("draw"); } Press(false); Look("let go"); for (int i = 0; i < 9000 && Me.Rod != Captain.RodState.Away; i++) { var l = Me.Line; Press(Me.Rod == Captain.RodState.Line && (l.Phase == FishPhase.Bite && l.Time > 0.2f || l.Phase == FishPhase.Fight && !l.Running), false, Me.Rod == Captain.RodState.Line && l.Running ? new Vector2(-l.Side, 0f) : default); Look(Me.Rod + " " + l.Phase); }
        Console.WriteLine($"hands: {(arm.Whole ? "" : "no arms here, not looked at; ")}{off:0.00} m off the pole at worst ({where}); the tip goes {quick:0} m/s at most ({whips})"); if (arm.Whole) Check(off < 0.06f, $"a hand {off:0.00} m off the pole, {where}"); Check(quick < 45f, $"the tip whips at {quick:0} m/s");
    }

    /// A raw oyster with nothing to open it with: seen tried, and nothing comes of it. With a blade it goes down; with bread in the other hand they eat that.
    static void Oyster_()
    {
        Dt = 1 / 60f; Fishing.Bare = false; _more = LegMore.Fire | LegMore.WashedUp; ItemObject Shell() => ItemSpawner.Live.FirstOrDefault(x => x != null && x.Held && x.Def.Id == "oysters"); int tried = 0;
        for (uint seed = 1; seed <= 6; seed++)
        {
            Aboard(seed, "water", "hardtack", "hammer"); Stand(0f, 1f, 0f); Rest(30); typeof(LegFire).GetMethod("Give", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(Sea.Fire, new object[] { ItemCatalog.FirstShell, 0 }); for (int i = 0; i < 240 && Shell() == null; i++) Rest(1); var o = Shell(); if (!Check(o != null, $"island {seed}: an oyster in the hand")) continue; tried++; Rest(30);
            int left = Sea.State.Fire.Left(o.Number); Body.Food = 0.3f; Rest(3); Check(Me.UseWords == "Eat", $"island {seed}: the prompt says {Me.UseWords}"); Tap(); Check(Me.Act == BodyAct.Eat && Field<float>(Me, "_eatKind") == EatPose.Shut, "seen trying"); Rest(150);
            Check(!Captain.Eating && Me.Act != BodyAct.Eat, "and leaves off"); Check(Body.Food < 0.3f && o.Held && Sea.State.Fire.Left(o.Number) == left, $"nothing comes of it, {Body.Food:0.00}, {Sea.State.Fire.Left(o.Number)} of {left}"); Check(Me.UseWords == "Eat", "and may be tried again");
            Body.Food = 1f; Rest(3); Check(Me.UseWords == "", "full: no prompt, " + Me.UseWords); Body.Food = 0.3f;
            var tin = Thing("hardtack"); Me.TakeFromRaft(tin); Rest(20); int bread = Sea.State.Left(tin.Number, "hardtack"); Tap(); Check(Field<float>(Me, "_eatKind") != EatPose.Shut, "bread first"); Rest(150); Check(Body.Food > 0.4f && Sea.State.Left(tin.Number, "hardtack") == bread - 1, $"bread feeds, {Body.Food:0.00}"); 
            var hands = Field<CaptainHands>(Me, "_hands"); if (ReferenceEquals(hands.Active, tin)) { Drop(); Rest(30); } Me.TakeFromRaft(Thing("hammer")); Rest(20); Body.Food = 0.3f; Rest(3); Check(Me.UseWords == "Eat", "with a hammer: " + Me.UseWords); Tap(); Check(Field<float>(Me, "_eatKind") == EatPose.Held, "opened and eaten"); Rest(150); Check(Body.Food > 0.32f, $"it feeds, {Body.Food:0.00}");
        }
        Check(tried > 0, "no oysters anywhere"); Console.WriteLine($"oysters tried on {tried} islands");
    }
}
