using System;
using System.Collections.Generic;
using System.Linq;
using Ahoy;
using UnityEngine;

static class PlayerLogicTests
{
    static int _run, _failed;
    // ItemCatalog itself needs Unity's native colour parser, so use one of each size instead.
    static readonly ItemDef[] Sizes =
    {
        new ItemDef { Id = "pocket", Size = ItemSize.Pocket }, new ItemDef { Id = "small", Size = ItemSize.Small },
        new ItemDef { Id = "big", Size = ItemSize.Big }, new ItemDef { Id = "heavy", Size = ItemSize.Heavy },
    };

    static void Check(bool ok, string what)
    {
        _run++;
        if (!ok) { _failed++; Console.WriteLine("FAIL  " + what); }
    }

    static void Near(float a, float b, float tol, string what) => Check(Mathf.Abs(a - b) <= tol, $"{what}: got {a:0.000}, wanted {b:0.000}");

    /// The second captain's coat is blue and hat red; skin, hair, brass and the glove stay as they were.
    static void Coat()
    {
        void Is(float r, float g, float b, Func<Color, bool> right, string what) { var c = CoatDye.Of(new Color(r / 255f, g / 255f, b / 255f)); Check(right(c), $"{what}: {c.r:0.00} {c.g:0.00} {c.b:0.00}"); }
        void Same(float r, float g, float b, string what) => Is(r, g, b, c => Mathf.Abs(c.r - r / 255f) + Mathf.Abs(c.g - g / 255f) + Mathf.Abs(c.b - b / 255f) < 0.02f, what + " stays");
        Is(236, 168, 24, c => c.b > 0.7f && c.r < 0.25f, "yellow coat to blue"); Is(200, 140, 30, c => c.b > 0.6f && c.r < 0.3f, "coat in shade to blue");
        Is(40, 75, 125, c => c.r > 0.5f && c.b < 0.3f, "blue hat to red"); Is(28, 55, 92, c => c.r > 0.4f && c.b < 0.2f, "hat in shade to red");
        Same(214, 144, 104, "skin"); Same(110, 50, 25, "hair"); Same(170, 98, 24, "leather"); Same(40, 180, 160, "teal"); Same(200, 45, 35, "red band"); Same(235, 230, 220, "white"); Same(0, 0, 0, "black");
        Check(CoatDye.Of(new Color(0.9f, 0.65f, 0.1f, 0.5f)).a == 0.5f, "see-through stays as it was");
    }

    /// What may begin an emote, everything that ends one, and what is heard and sent while it plays.
    static void Emoting()
    {
        const float dt = 1f / 60f; var fine = new EmoteState { Free = true };
        var seen = new HashSet<int>(); foreach (var d in EmoteTable.All)
        {
            Check(d.Number < 16 && seen.Add(d.Number), d.Id + " has a number of its own"); Check(d.Frames > 0 && !string.IsNullOrEmpty(d.Name), d.Id + " is filled in");
            foreach (bool t in new[] { false, true }) { byte b = EmoteTable.ToAct(d, t); Check(b >= EmoteTable.FirstAct && b <= 63 && EmoteTable.FromAct(b) == d, $"{d.Id} comes back off the wire"); }

            // Every way it ends, each at once.
            var ends = new (string, EmoteState)[] { ("walking", new EmoteState { Free = true, Walking = true }), ("another button", new EmoteState { Free = true, Acting = true }), ("anything else going on", new EmoteState()), ("both arms full", new EmoteState { Free = true, Both = true }), ("something in the left hand", new EmoteState { Free = true, Left = true }) };
            foreach (var (why, state) in ends)
            {
                var m = new EmoteMind(); m.Step(dt, state); m.Ask(d); m.Step(dt, state); Check(m.Now == null, $"{d.Id} doesn't begin with {why}");
                m = new EmoteMind(); m.Ask(d); m.Step(dt, fine); Check(m.Now == d && m.Time == 0f, d.Id + " begins"); for (int i = 0; i < 20; i++) m.Step(dt, fine); Check(m.Now == d, d.Id + " goes on");
                m.Step(dt, state); Check(m.Now == null && !m.Clapped, $"{why} ends {d.Id} in the same frame"); for (int i = 0; i < 90; i++) m.Step(dt, fine); Check(m.Now == null, $"{d.Id} doesn't come back after {why}");
            }
            var one = new EmoteState { Free = true, Right = true }; var h = new EmoteMind(); h.Ask(d); h.Step(dt, one); Check(h.Now != null == !d.BothHands, d.Id + " with something in the right hand");
            var over = new EmoteMind(); over.Ask(d); for (float t = 0f; t < 30f; t += dt) { over.Step(dt, fine); if (over.Now != null) Check(d.At(over.Time) >= 0f && d.At(over.Time) <= d.Length, d.Id + " stays inside its clip"); }
            Check(over.Now != null == d.Loops, d.Id + (d.Loops ? " goes on and on" : " ends by itself"));
        }
        Check(EmoteTable.FromAct(0) == null && EmoteTable.FromAct(31) == null && EmoteTable.FromAct(63) == null && EmoteTable.FromAct(255) == null, "other acts are no emotes");

        EmoteDef first = EmoteTable.All[0], next = EmoteTable.All[1];
        // Chosen on the move: waits a moment for them to stop, never stops them, and is soon forgotten.
        var walk = new EmoteState { Free = true, Walking = true }; var w = new EmoteMind(); w.Ask(first); for (int i = 0; i < 20; i++) { w.Step(dt, walk); Check(w.Now == null, "not while walking"); } w.Step(dt, fine); Check(w.Now == first, "begins once they stop");
        w = new EmoteMind(); w.Ask(first); for (int i = 0; i < 60; i++) w.Step(dt, walk); w.Step(dt, fine); Check(w.Now == null, "forgotten after a second's walk");
        w = new EmoteMind(); w.Ask(first); w.Step(dt, new EmoteState { Free = true, Acting = true }); w.Step(dt, fine); Check(w.Now == null, "a jump instead calls it off");
        // One after another, and the same again.
        w = new EmoteMind(); w.Ask(first); w.Step(dt, fine); bool turn = w.Turn; w.Step(0.2f, fine); w.Ask(first); w.Step(dt, fine); Check(w.Turn == turn && w.Time > 0.2f, "the same one goes on"); w.Ask(next); w.Step(dt, fine); Check(w.Now == next && w.Turn != turn, "another takes over"); w.End(); w.Ask(next); w.Step(dt, fine); Check(w.Turn == turn, "the same one again looks new on the wire");

        // Heard exactly once for each meeting of the palms, at any frame rate, round after round.
        foreach (float step in new[] { 1f / 144f, 1f / 60f, 1f / 30f, 0.05f })
            foreach (var d in EmoteTable.All)
            {
                var m = new EmoteMind(); m.Ask(d); m.Step(step, fine); int n = 0; float worst = 0f, t = 0f, end = d.Loops ? d.Length * 3f + step * 1.5f : d.Length;
                while (m.Now != null && t < end) { m.Step(step, fine); t += step; if (!m.Clapped) continue; n++; float at = d.At(t) * 30f, off = 1e9f; foreach (int f in d.Claps) off = Mathf.Min(off, at - f < 0f ? 1e9f : at - f); worst = Mathf.Max(worst, off / 30f); }
                Check(n == d.Claps.Length * (d.Loops ? 3 : 1), $"{d.Id} at {1f / step:0} fps: {n} claps"); Check(worst <= step + 0.001f, $"{d.Id} at {1f / step:0} fps: on the frame, {worst * 1000f:0} ms");
            }
        foreach (var d in EmoteTable.All) Check(!d.ClapsBetween(0f, 5f) && !d.ClapsBetween(2f, 1f), d.Id + ": no clap for a jump in time");
    }

    /// The button and the choosing, with a stick and with a mouse, for any number of things.
    static void Wheel()
    {
        const float dt = 1f / 60f; EmotePress.Out Hold(EmotePress b, float s) { for (float t = 0f; t < s; t += dt) if (b.Tick(true, dt) != EmotePress.Out.None) return EmotePress.Out.Tap; return b.Tick(false, dt); }
        var p = new EmotePress(); Check(Hold(p, 0.08f) == EmotePress.Out.Tap, "a tap is a tap"); Check(Hold(p, 0.5f) == EmotePress.Out.LetGo && !p.Open, "a hold chooses when let go"); Check(p.Tick(false, dt) == EmotePress.Out.None, "once");
        for (int i = 0; i < 30; i++) p.Tick(true, dt); Check(p.Open, "held, the wheel is open"); p.Cancel(); Check(!p.Open, "called off"); for (int i = 0; i < 30; i++) p.Tick(true, dt); Check(!p.Open, "stays shut until let go"); Check(p.Tick(false, dt) == EmotePress.Out.None, "and chooses nothing"); Check(Hold(p, 0.08f) == EmotePress.Out.Tap, "then works again"); p.Cancel(); Check(Hold(p, 0.08f) == EmotePress.Out.Tap, "called off with nothing held changes nothing");

        for (int n = 1; n <= 10; n++)
        {
            for (int i = 0; i < n; i++)
            {
                var w = new WheelPick(); var to = WheelPick.Place(i, n);
                w.Tick(n, Vector2.zero, to); Check(w.Chosen == i, $"stick to {i} of {n}, got {w.Chosen}"); w.Tick(n, Vector2.zero, to * 0.2f); w.Tick(n, Vector2.zero, Vector2.zero); Check(w.Chosen == i, $"{i} of {n} stands when the stick is let go");
                foreach (float off in new[] { -0.38f, 0.38f }) { float a = (i + off) * 2f * Mathf.PI / n; var x = new WheelPick(); x.Tick(n, Vector2.zero, new Vector2(Mathf.Sin(a), Mathf.Cos(a))); Check(x.Chosen == i, $"a thumb {off:0.00} of the way off {i} of {n} still gets it"); }
                var m = new WheelPick(); for (int k = 0; k < 12; k++) m.Tick(n, to * 12f, Vector2.zero); Check(m.Chosen == i, $"mouse to {i} of {n}, got {m.Chosen}"); m.Tick(n, to * -105f, Vector2.zero); Check(m.Chosen == -1, "mouse back to the middle: nothing");
            }
            var none = new WheelPick(); none.Tick(n, new Vector2(20f, 0f), Vector2.zero); Check(none.Chosen == -1, "a nudge of the mouse chooses nothing"); none.Tick(n, Vector2.zero, new Vector2(0.3f, 0f)); Check(none.Chosen == -1, "nor does a drifting stick");
        }
        // Up, right, down, left for four.
        Check((WheelPick.Place(0, 4) - Vector2.up).magnitude < 1e-3f && (WheelPick.Place(1, 4) - Vector2.right).magnitude < 1e-3f && (WheelPick.Place(2, 4) - Vector2.down).magnitude < 1e-3f && (WheelPick.Place(3, 4) - Vector2.left).magnitude < 1e-3f, "four sit up, right, down and left");
        // On the line between two, a trembling thumb doesn't flicker.
        var edge = new WheelPick(); int changes = 0, was = -2; for (int i = 0; i < 200; i++) { float a = Mathf.PI / 4f + (i % 2 == 0 ? 0.03f : -0.03f); edge.Tick(4, Vector2.zero, new Vector2(Mathf.Sin(a), Mathf.Cos(a))); if (edge.Chosen != was) { changes++; was = edge.Chosen; } } Check(changes == 1, $"no flicker on the line, {changes}");
        edge.Tick(0, Vector2.zero, Vector2.up); Check(edge.Chosen == -1, "an empty wheel offers nothing");
    }

    static int Main()
    {
        Carry(); Arc(); Assist(); Footing(); Devices(); Floating(); Coat(); Emoting(); Wheel(); Uses(); Strikes();
        Console.WriteLine($"{_run - _failed} of {_run} checks passed");
        return _failed == 0 ? 0 : 1;
    }

    static void Strikes()
    {
        foreach (float dt in new[] { 1 / 20f, 1 / 30f, 1 / 60f, 1 / 144f })
            foreach (var (id, threat, hits, wait) in new[] { ("cutlass", true, false, 0.35f), ("cutlass", false, false, 0.35f), ("harpoon", true, false, 1.8f), ("harpoon", true, true, 0.5f), ("harpoon", false, false, 0.5f), ("oar", true, false, 0.5f), ("shovel", true, false, 0.5f), ("keg", true, false, 0.5f), (null, true, false, 0.5f) })
            {
                // Hammering the button for ten seconds.
                var c = new StrikeClock(); int begun = 0, landed = 0; float t = 0, last = -9, least = 99, most = 0, slow = 0; string at = $"{1 / dt:0}/s {id ?? "a boot"}, threat {threat}, hits {hits}";
                for (; t < 10f; t += dt)
                {
                    if (c.Tick(dt)) { landed++; slow = MathF.Max(slow, t - last); Check(t - last > StrikeRules.Contact - 0.001f, at + ": not before the contact"); c.Landed(hits); }
                    if (c.Begin(id, threat)) { begun++; if (last >= 0) { least = MathF.Min(least, t - last); most = MathF.Max(most, t - last); } last = t; }
                }
                Check(landed == begun || landed == begun - 1, $"{at}: each blow lands once, {begun} {landed}"); Check(least > wait - 0.002f && most < wait + dt + 0.002f, $"{at}: ready again after {least:0.000} to {most:0.000}"); Check(slow < StrikeRules.Contact + dt + 0.002f, $"{at}: lands after {slow:0.000}");
            }
        var x = new StrikeClock(); x.Begin("harpoon", true); x.Cancel(); for (int i = 0; i < 100; i++) Check(!x.Tick(0.016f), "cancelled, it never lands"); Check(x.Ready, "and may strike again");
        foreach (var (id, k) in new[] { ("cutlass", SwingKind.Slash), ("harpoon", SwingKind.Stab), ("oar", SwingKind.Beat), ("shovel", SwingKind.Beat), ("keg", SwingKind.Shove), (null, SwingKind.Boot) }) Check(StrikeRules.Kind(id) == k && (int)k <= 5, $"{id}: {StrikeRules.Kind(id)}");
    }

    static void Uses()
    {
        // In the hand: whatever there is room for. Out of a pocket: only what is plainly wanted.
        foreach (var (id, kind, food) in new[] { ("hardtack", UseKind.Eat, true), ("limes", UseKind.Eat, true), ("water", UseKind.Drink, false), ("rum", UseKind.Drink, false) })
            foreach (bool hand in new[] { true, false }) for (int left = 0; left < 3; left++) for (float need = 0f; need <= 1f; need += 0.01f)
            {
                var got = UseRules.Of(id, hand, left, true, food ? need : 0f, food ? 0f : need); bool may = left > 0 && need < (hand ? 0.98f : 0.42f);
                Check(got == (may ? kind : UseKind.None), $"{id}, in the hand {hand}, {left} left, need {need:0.00}: {got}");
            }
        Check(UseRules.Of("lantern", true, 0, true, 1, 1) == UseKind.PutOut && UseRules.Of("lantern", true, 0, false, 1, 1) == UseKind.Light, "the lantern goes out and on");
        Check(UseRules.Of("lantern", false, 0, true, 0, 0) == UseKind.None, "a lantern that isn't in the hand is let be");
        foreach (var id in new[] { "hats", "keg", "saw", "hammer", "spyglass", "nothing at all" }) Check(UseRules.Of(id, true, 5, true, 0, 0) == UseKind.None, id + " does nothing by a tap");
        foreach (UseKind k in Enum.GetValues(typeof(UseKind))) Check((UseRules.Words(k) == "") == (k == UseKind.None), k + " says what it does");

        foreach (float dt in new[] { 1 / 20f, 1 / 30f, 1 / 60f, 1 / 144f })
        {
            var p = new UsePress(); Check(p.Tick(true, true, false, dt) && !p.Tick(false, true, false, dt) && !p.Tick(false, false, false, dt), $"{1 / dt:0}/s: with no glass a press acts at once, and once");
            int taps = 0; bool looked = false; for (int i = 0; i < 200; i++) { if (p.Tick(i == 0, i < 100, true, dt)) taps++; looked |= p.Looking; if ((i + 1) * dt < 0.19f) Check(!p.Looking, "not before it is held"); }
            Check(looked && taps == 0 && !p.Looking, $"{1 / dt:0}/s: held it looks, does nothing else, and ends when let go");
            taps = 0; for (int i = 0; i < 20; i++) if (p.Tick(i == 0, i < 2, true, dt)) taps++; Check(taps == 1 && !p.Looking, $"{1 / dt:0}/s: a tap is a tap, {taps}");
            for (int i = 0; i < 100; i++) p.Tick(i == 0, true, i < 60, dt); Check(!p.Looking, "the glass gone, it is down");
            for (int i = 0; i < 60; i++) p.Tick(i == 0, true, true, dt); p.Cancel(); for (int i = 0; i < 60; i++) Check(!p.Tick(false, true, true, dt) && !p.Looking, "lowered, it stays down until the next press");

            var c = new CargoPress(); var seen = new List<CargoPress.Out>(); for (int i = 0; i < 60; i++) seen.Add(c.Tick(i == 0, true, true, dt));
            Check(seen.Count(o => o == CargoPress.Out.Paddle) == 1 && !seen.Contains(CargoPress.Out.Take), $"{1 / dt:0}/s: held over cargo it is the paddle, once"); Check(c.Tick(false, false, true, dt) == CargoPress.Out.Nothing, "and letting go takes nothing");
            seen.Clear(); for (int i = 0; i < 20; i++) seen.Add(c.Tick(i == 0, i < 2, true, dt)); Check(seen.Count(o => o == CargoPress.Out.Take) == 1 && !seen.Contains(CargoPress.Out.Paddle), $"{1 / dt:0}/s: a tap takes it, once");
            for (int i = 0; i < 30; i++) Check(c.Tick(i == 0, true, false, dt) == CargoPress.Out.Nothing, "no cargo there: not its business");
        }
    }

    static void Carry()
    {
        var c = new CarryLoad<string>(); var outs = new List<string>();
        Check(c.Active == null, "empty hands hold nothing");
        Check(c.Add("rope", ItemSize.Small, outs) == CarrySlot.RightHand, "first small goes right");
        Check(c.Add("tin", ItemSize.Small, outs) == CarrySlot.LeftHand, "second small goes left");
        Check(c.Active == "tin", "newest is thrown first");
        Check(c.WouldSwap(ItemSize.Small) && !c.WouldSwap(ItemSize.Pocket), "full hands swap, pockets still free");
        Check(c.Add("limes", ItemSize.Pocket, outs) == CarrySlot.Pocket && outs.Count == 0, "pocket needs no hands");
        Check(c.Active == "tin", "hands are thrown before pockets");
        c.Add("hammer", ItemSize.Small, outs);
        Check(outs.Count == 1 && outs[0] == "rope" && c.Right == "hammer", "third small replaces the oldest, in its hand");
        outs.Clear();
        Check(c.Add("cask", ItemSize.Big, outs) == CarrySlot.BothHands && outs.Count == 2, "big empties both hands");
        Check(c.Count == 2 && c.TwoHanded == "cask", "pocket survives a big pick-up");
        outs.Clear(); c.Add("tin", ItemSize.Small, outs);
        Check(outs.Count == 1 && outs[0] == "cask" && c.Right == "tin", "small replaces big");
        outs.Clear(); c.Add("tin", ItemSize.Small, outs);
        Check(c.Count == 2 && outs.Count == 0, "same thing twice is ignored");
        c.Add("p2", ItemSize.Pocket, outs); c.Add("p3", ItemSize.Pocket, outs); c.Add("p4", ItemSize.Pocket, outs);
        Check(outs.Count == 1 && outs[0] == "limes", "fourth pocket item pushes out the first");
        c.Remove("tin");
        Check(c.Active == "p4", "with empty hands the newest pocket item is next");
    }

    static void Arc()
    {
        var gravities = new[] { Vector3.down * 18f, new Vector3(6f, -16.5f, 2f), new Vector3(-9f, -14f, -6f) };
        foreach (var g in gravities)
            foreach (var def in Sizes)
                for (int k = 0; k < 40; k++)
                {
                    float a = k * 0.7f, dist = 0.4f + k * 0.4f, drop = -4f + (k % 7) * 0.7f;
                    var o = new Vector3(-3.2f, 1.1f, 0.4f);
                    var target = o + new Vector3(Mathf.Cos(a) * dist, drop, Mathf.Sin(a) * dist);
                    var s = ThrowArc.Solve(o, target, g, def.Size, def.ThrowRange);
                    var end = ThrowArc.At(o, s.Velocity, g, s.Time);
                    Check(!float.IsNaN(end.x) && (end - s.Target).magnitude < 0.02f, $"{def.Id} arc {k} reaches its target ({end} vs {s.Target})");
                    var up = -g.normalized; var d = s.Target - o;
                    Check((d - up * Vector3.Dot(d, up)).magnitude <= def.ThrowRange + 0.01f, $"{def.Id} arc {k} stays in range");
                    if (!s.OutOfRange && dist > 0.8f && drop < 0f && Vector3.Angle(up, Vector3.up) < 1f)
                        Check((s.Target - target).magnitude < 0.02f, $"{def.Id} arc {k} hits an in-range target exactly");
                    Check(s.Velocity.magnitude < 24f, $"{def.Id} arc {k} speed is sane ({s.Velocity.magnitude:0.0})");
                }
        var raftVel = new Vector3(-0.3f, 0.2f, 0.1f); var from = new Vector3(-3.4f, 1.1f, 0.5f); var raft = new Vector3(-10f, -2f, 1.5f);
        var m = ThrowArc.SolveMoving(from, raft, raftVel, gravities[0], ItemSize.Small, 12f);
        Check((ThrowArc.At(from, m.Velocity, gravities[0], m.Time) - (raft + raftVel * m.Time)).magnitude < 0.05f, "leads a drifting raft");
        // Heavy things from the gangway must reach the raft where it starts.
        var rail = new Vector3(-ShipLayout.DeckHalfWidth + 0.1f - 0.6f, 0.9f, 0.5f);
        float nearEdge = ShipLayout.RaftStart.x + ShipLayout.RaftSize.x * 0.5f;
        var heavy = ThrowArc.Solve(rail, new Vector3(nearEdge - 0.6f, -2.4f, 0.5f), gravities[0], ItemSize.Heavy, 2f);
        Check(!heavy.OutOfRange, "the bell can be shoved onto the raft at the start");
        OverRail(gravities[0]);
    }

    /// Every big thing, thrown at the raft from within two and a half metres of the port rail, passes over it. Sizes as in ItemCatalog.
    static void OverRail(Vector3 g)
    {
        var big = new (string Id, Vector3 Bounds)[]
        {
            ("water", new Vector3(0.6f, 0.8f, 0.6f)), ("sailcloth", new Vector3(1.1f, 0.35f, 0.4f)), ("oar", new Vector3(0.25f, 0.12f, 2.2f)),
            ("portrait", new Vector3(0.9f, 1.15f, 0.1f)), ("harpoon", new Vector3(0.18f, 0.12f, 2.1f)), ("barrel", new Vector3(0.7f, 0.9f, 0.7f)),
        };
        float rail = -ShipLayout.DeckHalfWidth + 0.06f;
        foreach (var (id, size) in big)
        {
            var def = new ItemDef { Id = id, Size = ItemSize.Big, Bounds = size };
            float deep = size.z > 1.6f ? 0.1f : size.z * 0.5f, reach = 0.45f + (size.z > 1.6f ? 0.2f : deep);
            for (float back = 0.4f; back < 2.7f; back += 0.2f)
            {
                var from = new Vector3(rail + back - reach, ThrowArc.ReleaseHeight(def), -2f);
                var shot = ThrowArc.Solve(from, new Vector3(ShipLayout.RaftStart.x, -2f, -2f), g, def.Size, def.ThrowRange);
                float lowest = 99f;
                for (float t = 0f; t < shot.Time; t += 0.004f)
                {
                    var p = ThrowArc.At(from, shot.Velocity, g, t);
                    if (Mathf.Abs(p.x - rail) < deep + 0.06f) lowest = Mathf.Min(lowest, p.y - size.y * 0.5f - ShipLayout.RailHeight);
                }
                Check(lowest > 0f, $"{id} thrown {back:0.0} m from the rail clears it ({lowest:0.00})");
            }
        }
    }

    static void Assist()
    {
        var half = ShipLayout.RaftSize * 0.5f; float pull;
        var p = AimAssist.Pull(new Vector2(0.2f, -0.3f), half, 1f, out pull);
        Check((p - new Vector2(0.2f, -0.3f)).magnitude < 1e-4f, "a good aim is left alone");
        p = AimAssist.Pull(new Vector2(2.3f, 0f), half, 1f, out pull);
        Check(p.x < half.x - 0.1f && pull > 0.7f, "a near miss lands on board");
        p = AimAssist.Pull(new Vector2(half.x + 2.5f, 0f), half, 1f, out pull);
        Near(p.x, half.x + 2.5f, 1e-4f, "a wild throw is not touched");
        float last = float.MaxValue;
        for (float x = half.x; x < half.x + 3f; x += 0.1f) { AimAssist.Pull(new Vector2(x, 0f), half, 0.6f, out pull); Check(pull <= last + 1e-5f && pull <= 0.6f, "pull fades with distance"); last = pull; }
        Near(AimAssist.Grip(0f, 0.75f), 1f, 1e-4f, "an aim over the raft rides with it"); Near(AimAssist.Grip(2f, 1f), 0f, 1e-4f, "and lets go beside it"); Near(AimAssist.Grip(0f, 0f), 0f, 1e-4f, "or with aim help off");
        // Quick throws, from the ship's side of the raft (+x in its frame), looking at it (-x).
        bool Q(float x, float z, Vector2 look, float range) => AimAssist.Quick(new Vector2(x, z), look, half, range, false, out var s) && (s - new Vector2(x, z)).magnitude <= range + 1e-4f && AimAssist.Outside(s, half - Vector2.one * 0.5f) <= 0f;
        Check(Q(6f, 0f, Vector2.left, 6f) && Q(9f, 2f, Vector2.left, 12f), "facing the raft in range goes aboard");
        Check(!Q(9f, 0f, Vector2.left, 6f) && !Q(6f, 0f, Vector2.left, 2f), "too far does not");
        Check(!Q(6f, 0f, Vector2.right, 12f) && !Q(6f, 0f, Vector2.up, 12f), "facing away does not");
        Check(AimAssist.Quick(new Vector2(6f, 0f), Vector2.right, half, 14f, true, out _), "at the raft's side it doesn't matter where you look");
        Check(AimAssist.Alongside(new Vector3(-3.4f, 0f, 0.5f)) && !AimAssist.Alongside(new Vector3(0f, 0f, 0.5f)) && !AimAssist.Alongside(new Vector3(-3f, ShipLayout.HoldFloorY, 0f)), "alongside means at the port rail, not below");
        // Homing: the raft jumps about in the flight and the thing still comes down on it, clear of the rail on the way.
        for (float far = 2f; far <= 11f; far += 1f)
        {
            var g = new Vector3(0.6f, -17.8f, 1.5f); var pos = new Vector3(-3.5f, 1.65f, 0f); Vector3 Deck(float t) => new Vector3(-3.5f - far, -2f + 0.9f * Mathf.Sin(t * 2.4f + far), 0.5f * t);
            var shot = ThrowArc.Solve(pos, Deck(0f), g, ItemSize.Big, 14f); var v = shot.Velocity; float left = shot.Time, now = 0f, atRail = 99f; const float dt = 0.02f;
            while (left > 0.08f) { now += dt; left -= dt; if (left < 0.08f) break; v = AimAssist.Homing(pos, Deck(now), g, left); v += g * dt; pos += v * dt; if (pos.x > -4.2f) atRail = Mathf.Min(atRail, pos.y); }
            Check((pos + v * left + g * (0.5f * left * left) - Deck(now)).magnitude < 0.45f, $"homes in on a heaving raft {far:0} m off ({(pos + v * left - Deck(now)).magnitude:0.00})");
            Check(atRail > 1.45f, $"and still clears the rail ({atRail:0.00})");
        }
        Check(Q(3.2f, 0f, Vector2.left, 2.05f), "a heavy shove from the edge reaches the near side");
        Near(AimAssist.Friction(5f, 1f), 1f, 1e-4f, "no stick drag away from the raft");
    }

    static Vector2 Walk(float tiltDeg, Vector2 stick, float seconds, ref DeckFooting.State st, float burden = 0f, bool grip = false, float speed = 5.5f, Vector2 v = default)
    {
        // World up leans towards +x, so +x is uphill.
        var i = new DeckFooting.Input { Stick = stick, Speed = speed, WorldUpFlat = new Vector2(Mathf.Sin(tiltDeg * Mathf.Deg2Rad), 0f), Gravity = 18f, Burden = burden, GoodGrip = grip };
        for (float t = 0; t < seconds; t += 1f / 60f) v = DeckFooting.Step(ref st, v, i, 1f / 60f);
        return v;
    }

    static void Footing()
    {
        var st = new DeckFooting.State();
        Near(Walk(0f, Vector2.right, 1f, ref st).magnitude, 5.5f, 0.05f, "level run speed");
        st = default; Check(Walk(0f, Vector2.right, 0.2f, ref st).x > 4.4f, "gets going quickly");
        st = default; Near(Walk(0f, Vector2.zero, 0.5f, ref st, v: new Vector2(5.5f, 0)).magnitude, 0f, 0.05f, "stops quickly");
        st = default; float up = Walk(20f, Vector2.right, 1f, ref st).x; Check(up > 1.8f && up < 3.8f && !st.Sliding, $"20 degrees uphill is slow but possible ({up:0.0})");
        st = default; float steps = Walk(12f, Vector2.right, 1f, ref st, grip: true).x; float plank; st = default; plank = Walk(12f, Vector2.right, 1f, ref st).x;
        Check(steps > plank + 0.4f && steps < 5.5f, $"stairs grip on a tilting ship ({steps:0.0} against {plank:0.0})");
        Near(DeckFooting.StairFactor(-1f), 1f, 1e-4f, "stairs cost nothing going down"); Near(DeckFooting.StairFactor(0.7f), 0.82f, 1e-4f, "stairs cost a little going up");
        // The probe reading for a resting capsule, worked out from the shapes, for every slope that can be walked.
        for (float a = 0f; a < 50f; a += 2f)
        {
            float R = 0.33f, skin = 0.03f, ball = R * 0.92f, tan = Mathf.Tan(a * Mathf.Deg2Rad), cos = Mathf.Cos(a * Mathf.Deg2Rad);
            float centre = (R + skin) / cos, touch = ball / cos; // heights above the ramp, straight under the middle
            Near(DeckFooting.RestGap(cos, skin, R, ball), centre - touch - (R - ball), 1e-4f, $"at rest on {a:0} degrees");
        }
        st = default; float dn = Walk(12f, Vector2.left, 1f, ref st).x; Check(dn < -5.8f && !st.Sliding, $"downhill is faster ({dn:0.0})");
        st = default; float still = Walk(15f, Vector2.zero, 1f, ref st).x; Check(still < -0.2f && still > -1.2f && !st.Sliding, $"standing still drifts ({still:0.00})");
        st = default; float slide = Walk(31f, Vector2.zero, 1.2f, ref st).x; Check(st.Sliding && slide < -4f, $"31 degrees slides ({slide:0.0})");
        st = default; Check(Walk(31f, new Vector2(0f, 1f), 1.2f, ref st).y > 2f && st.Sliding, "a slide can be steered across");
        st = default; Walk(33f, Vector2.right, 1f, ref st); Check(!st.Sliding, "digging in uphill holds at 33 degrees");
        st = default; Walk(20f, Vector2.zero, 1f, ref st, 1f); Check(st.Sliding, "the Bell slides away with you at 20 degrees");
        st = default; Walk(20f, Vector2.zero, 1f, ref st, 1f, true); Check(!st.Sliding, "but not on the stairs");
        st = default; var v = Walk(35f, Vector2.zero, 1.5f, ref st); Check(v.magnitude <= DeckFooting.MaxSlide + 0.01f, "slides have a top speed");
        v = Walk(5f, Vector2.zero, 1.5f, ref st, v: v); Check(!st.Sliding && v.magnitude < 0.6f, "back on your feet when the deck levels");
        // The same second must come out much the same at any frame rate.
        float V(float dt) { var s = new DeckFooting.State(); var vel = Vector2.zero; var i = new DeckFooting.Input { Speed = 5.5f, WorldUpFlat = new Vector2(0.53f, 0f), Gravity = 18f }; for (float t = 0; t < 1f - dt * 0.5f; t += dt) vel = DeckFooting.Step(ref s, vel, i, dt); return vel.magnitude; }
        Near(V(1f / 30f), V(1f / 144f), 0.35f, "frame rate doesn't change the slide");
    }

    static void Floating()
    {
        // The roughest sea ShipMotion makes: its four waves at full violence, swimming across them.
        var waves = new[] { new Vector4(0.80f, 0.60f, 0.55f, 23f), new Vector4(-0.35f, 0.94f, 0.34f, 13.5f), new Vector4(0.98f, -0.20f, 0.20f, 7.9f), new Vector4(-0.70f, -0.71f, 0.10f, 4.3f) };
        float Sea(float x, float t) { float h = 0; foreach (var w in waves) { float k = 2f * Mathf.PI / w.w; h += w.z * Mathf.Sin(k * w.x * x - Mathf.Sqrt(9.81f * k) * t); } return h * 1.35f; }
        foreach (float dt in new[] { 1f / 144f, 1f / 60f, 1f / 30f, 0.05f })
        {
            var b = new Buoyancy(); float y = Sea(0f, 0f) - 1.2f, rise = 0f, least = 9f, most = 0f;
            for (float t = 0f; t < 60f; t += dt)
            {
                float depth = Sea(-4.6f * t, t) - y;
                if (t > 1f) { least = Mathf.Min(least, depth); most = Mathf.Max(most, depth); }
                rise = b.Step(depth, rise, 1.2f, dt); y += rise * dt;
            }
            Check(least > 0.7f && most < 1.7f, $"head stays above water at {1f / dt:0} fps (feet {least:0.00} to {most:0.00} under)");
        }
        // Falling in from the rail: goes under, comes back up, settles.
        var c = new Buoyancy(); float yy = -1.3f, v = -7f, deepest = 0f;
        for (float t = 0f; t < 4f; t += 1f / 60f) { v = c.Step(-yy, v, 1.2f, 1f / 60f); yy += v / 60f; deepest = Mathf.Max(deepest, -yy); }
        Check(deepest > 1.66f && deepest < 2.6f, $"dunked on the way in ({deepest:0.00})");
        Near(-yy, 1.2f, 0.05f, "settles at the right depth");
    }

    static void Devices()
    {
        var d = new DeviceArbiter(); d.Reset(false); float dt = 1f / 60f;
        for (int i = 0; i < 300; i++) d.Tick(dt, false, 0.15f, false, 0f);
        Check(!d.Gamepad, "stick drift doesn't switch");
        for (int i = 0; i < 12; i++) d.Tick(dt, false, 0.9f, false, 0f);
        Check(d.Gamepad, "a held stick does");
        d.Tick(dt, false, 0f, false, 500f); Check(d.Gamepad, "mouse can't snatch it straight back");
        for (int i = 0; i < 120; i++) d.Tick(dt, false, 0f, false, 2f);
        Check(d.Gamepad, "a nudged mouse doesn't switch");
        d.Tick(dt, false, 0f, true, 0f); Check(!d.Gamepad, "a key press does, at once");
        d.Tick(dt, true, 0f, false, 0f); Check(d.Gamepad, "a pad press does, at once");
        for (int i = 0; i < 60; i++) d.Tick(dt, false, 0f, false, 0f);
        for (int i = 0; i < 6; i++) d.Tick(dt, false, 0f, false, 40f);
        Check(!d.Gamepad, "a real mouse sweep does");
    }
}
