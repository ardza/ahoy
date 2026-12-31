// The raft lost and another one built, alone, by the real captain on his own feet with the real buttons. "PaddleTests build [from to]"; "PaddleTests build where" looks at where logs can lie on many islands.
using System;
using System.Collections.Generic;
using System.Linq;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

static partial class Program
{
    static Transform Isle => Sea.Island.transform; static RaftFrame Frame_ => State.Frame; static Vector3 Feet => Me.transform.position;
    static readonly bool Tell = Environment.GetEnvironmentVariable("TELL") != null; static float _clock;
    static void Step(Vector2 stick, bool use = false, bool grab = false) { Body.Food = Mathf.Max(Body.Food, 0.5f); Body.Water = Mathf.Max(Body.Water, 0.5f); Press(use, grab, stick); _clock += Dt; }
    static void Wait(float s) { for (float t = 0f; t < s; t += Dt) Step(default); }
    static float Level(Vector3 d) => Mathf.Sqrt(d.x * d.x + d.z * d.z);
    static void Face(Vector3 to) { var d = to - Feet; Me.Rig.Yaw = Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 360f); }

    /// The way a person would go, on a half metre grid: no deep water, nothing steep, round what stands there.
    static List<Vector3> Way(Vector3 a, Vector3 b)
    {
        const float G = 0.5f; var s = Sea.Plan.Shape; Vector3 la = Isle.InverseTransformPoint(a), lb = Isle.InverseTransformPoint(b); (int, int) Cell(Vector3 p) => (Mathf.RoundToInt(p.x / G), Mathf.RoundToInt(p.z / G)); var start = Cell(la); var end = Cell(lb);
        var cost = new Dictionary<(int, int), float> { [start] = 0f }; var back = new Dictionary<(int, int), (int, int)>(); var open = new PriorityQueue<(int x, int z), float>(); open.Enqueue(start, 0f);
        while (open.TryDequeue(out var c, out _) && cost.Count < 60000)
        {
            if (Math.Abs(c.x - end.Item1) + Math.Abs(c.z - end.Item2) <= 1) { var l = new List<Vector3> { b }; for (var q = c; q != start; q = back[q]) l.Add(Isle.TransformPoint(new Vector3(q.x * G, 0f, q.z * G))); l.Reverse(); return l; }
            float h0 = s.Height(c.x * G, c.z * G); for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
            {
                if (dx == 0 && dz == 0) continue; var n = (c.x + dx, c.z + dz); float x = n.Item1 * G, z = n.Item2 * G, h = s.Height(x, z), d = G * Mathf.Sqrt(dx * dx + dz * dz); if (h < -0.5f || Mathf.Abs(h - h0) > d * 0.7f || Ground.Stands(s, x, z, 0.5f) > -50f) continue;
                float w = cost[c] + d; if (cost.TryGetValue(n, out float had) && had <= w) continue; cost[n] = w; back[n] = c; open.Enqueue(n, w + G * Mathf.Sqrt((n.Item1 - end.Item1) * (n.Item1 - end.Item1) + (n.Item2 - end.Item2) * (n.Item2 - end.Item2)));
            }
        }
        return null;
    }
    static bool Walk(Vector3 to, float close)
    {
        for (int again = 0; again < 4; again++)
        {
            var way = Way(Feet, to); if (way == null) return false; int i = 0; float stuck = 0f; while (i < way.Count && stuck < 3f) { bool last = i == way.Count - 1; if (Level(way[i] - Feet) < (last ? close : 0.45f)) { i++; stuck = 0f; continue; } if (Level(to - Feet) < close) return true; Face(way[i]); Step(new Vector2(0f, 1f)); stuck += Dt; }
            if (i >= way.Count || Level(to - Feet) < close) return true;
        }
        return false;
    }
    static IEnumerable<ItemObject> Lying(string id) => ItemSpawner.Live.Where(x => x != null && x.Def.Id == id && x.gameObject.activeInHierarchy && !x.Held && !x.Aboard).OrderBy(x => Level(x.transform.position - Feet));
    /// Walks to the nearest one and takes it. False: there is none that can be got.
    static bool Fetch(string id)
    {
        int had = CaptainHands.Own.Held.Count(d => d.Id == id); foreach (var it in Lying(id).Take(4).ToArray())
        {
            if (!Walk(it.transform.position, 1.1f)) { if (Tell) Console.WriteLine($"  no way to {id} from {Isle.InverseTransformPoint(Feet)} to {Isle.InverseTransformPoint(it.transform.position)}, {Level(it.transform.position - Feet):0} m left"); continue; } Face(it.transform.position); Wait(0.2f); /* loose things have no bodies here to be felt for: within reach it is theirs */ Pick.Invoke(Me, new object[] { it }); Wait(0.25f); if (CaptainHands.Own.Held.Count(d => d.Id == id) > had) return true;
            if (Tell) Console.WriteLine($"  can't take {id} at {Level(it.transform.position - Feet):0.0} m, focus {Me.Focus?.Prompt}, holds {string.Join(" ", CaptainHands.Own.Held.Select(d => d.Id))}");
        }
        return false;
    }
    static readonly System.Reflection.MethodInfo Pick = typeof(Captain).GetMethod("Take", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    static bool Work(string words, float most, Func<bool> done) { for (float t = 0f; t < most; t += Dt) { Step(default, true); if (done()) { Step(default); return true; } } Step(default); return false; }

    /// Everything from the beach on. Seconds until she floats; -1 if it can't be done.
    static float BuildOne(string at, int logs, bool oda = false)
    {
        _clock = 0f; float laid = 0f; for (int k = 0; k < logs; k++)
        {
            bool got = false; for (int wait = 0; wait < 12 && !got; wait++) { got = Fetch("driftwood"); if (!got) Wait(20f); } if (!Check(got, $"{at}: a log to be had for {k}, {Lying("driftwood").Count()} lie about")) return -1f;
            if (k == 0)
            {
                // Along the water from where it lay, until it can be put down.
                bool found = false; Vector3 on = default; var from = Sea.Plan.OnChart(Feet); for (float r = 0f; r < 60f && !found; r += 1f) for (int a = 0; a < 16 && !found; a++) { var c = from + Chart2.Dir(a * 22.5f) * r; if (!Sea.Plan.BuildAt(c, out var b, out _)) continue; on = Sea.Plan.World(b); if (Way(Feet, on) == null) continue; found = true; }
                if (!Check(found, at + ": somewhere to begin")) return -1f; Walk(on, 0.7f); Wait(0.2f);
            }
            else
            {
                var side = Boat.right * ((k % 2 == 0 ? 1f : -1f) * (Frame_.Logs * 0.25f + 1.3f)); var to = Boat.position + side; if (Way(Feet, to) == null) to = Boat.position - side; Walk(to, 0.5f); Face(Boat.position); Wait(0.3f);
            }
            int had = Frame_.Sort == RaftSort.Logs ? Frame_.Logs : 0; string words = Me.UseWords; if (!Check(Work("", 4f, () => Frame_.Sort == RaftSort.Logs && Frame_.Logs == had + 1), $"{at}: log {k} goes down ({words}), {Frame_.Sort} {Frame_.Logs}, holds {string.Join(" ", CaptainHands.Own.Held.Select(d => d.Id))}, {(Raft.Current == null ? "none" : (Boat.position - Feet).ToString())}")) return -1f;
            Check(!CaptainHands.Own.Held.Any(d => d.Id == "driftwood") && Raft.Current != null && State.Aground, $"{at}: it lies there and is in nobody's hands"); if (Tell) Console.WriteLine($"  {at}: log {k + 1} after {_clock:0} s");
        }
        laid = _clock; int knots = 0; while (knots < (logs - 1) * 2)
        {
            if (!CaptainHands.Own.Held.Any(d => d.Id == "rope")) { bool rope = Lying("rope").Any() && Fetch("rope"); if (!rope) { bool two = false; for (int wait = 0; wait < 16 && !two; wait++) { two = Fetch("vine"); if (!two) Wait(20f); } if (!Check(two, at + ": a vine")) return -1f; var v = Lying("vine").FirstOrDefault(); for (int wait = 0; wait < 16 && v == null; wait++) { Wait(20f); v = Lying("vine").FirstOrDefault(); } if (!Check(v != null && Walk(v.transform.position, 0.8f), at + ": another vine")) return -1f; Face(v.transform.position); Wait(0.3f); Check(Work("", 5f, () => CaptainHands.Own.Held.Any(d => d.Id == "rope")), $"{at}: two vines make a rope: {Me.UseWords}"); if (Tell) Console.WriteLine($"  {at}: a rope after {_clock:0} s"); } }
            if (!CaptainHands.Own.Held.Any(d => d.Id == "rope")) return -1f; int j = -1, e = -1; float best = 1e9f; for (int a = 0; a < logs - 1; a++) for (int b = 0; b < 2; b++) if (!Frame_.IsTied(a, b) && Frame_.Next(a)) { var p = Knot(a, b); float d = Level(p - Feet); if (d < best) { best = d; j = a; e = b; } }
            var k_ = Knot(j, e); var stand = k_ + Boat.forward * ((e == 0 ? 1f : -1f) * 0.45f); if (Isle.InverseTransformPoint(stand) is var q && Sea.Plan.Shape.Height(q.x, q.z) < -0.3f) stand = k_; Walk(stand, 0.35f); Face(k_); Wait(0.25f); for (int i = 0; i < 10 && !Me.UseWords.StartsWith("Hold"); i++) Wait(0.1f); /* nobody presses before it is offered */ var tied = Frame_.Tied; string words = Me.UseWords; float t0 = _clock; if (!Check(Work("", 7f, () => Frame_.Tied != tied), $"{at}: knot {knots} at {j} {e} ({words}) {Boat.InverseTransformPoint(Feet)} holds {string.Join(" ", CaptainHands.Own.Held.Select(d => d.Id))}")) return -1f; knots++; if (oda) _odaKnots.Add(_clock - t0); if (Tell) Console.WriteLine($"  {at}: knot {knots} after {_clock:0} s"); Wait(0.4f);
        }
        Check(Frame_.Floats && Frame_.Room == logs - 1 && Frame_.Sound, $"{at}: she holds"); float all = _clock; _laid.Add(laid); return all;
    }
    static Vector3 Knot(int j, int e) { var p = Frame_.KnotAt(j, e); return Boat.TransformPoint(new Vector3(p.x, 0f, p.y)); } static readonly List<float> _laid = new(), _odaKnots = new();

    static HashSet<int> _hers = new();
    static float LoseHer(string at, uint seed, int turn, string[] haul, string inHand)
    {
        Aboard(seed, haul); if (inHand != null) { By(inHand); Take(inHand); } if (haul.Contains("limes")) { By("limes"); Take("limes"); Check(Holds("limes"), at + ": a net of limes in the pocket"); } var v = Sea.Leg.Voyage; var isle = Sea.Plan.Island; float dir = turn; float r = isle.Radius + 25f; v.PutLeg(isle.At + Chart2.Dir(dir) * r, 0f); Rest(2); Stand(0f, 0f, 0f); Rest(5);
        for (int i = 0; i < 4; i++) v.Timbers.State.SetLeak(i, LeakStage.Runs); v.Timbers.State.Water = 0.95f; Body.Food = Body.Water = 0.9f; int lost = v.Lost; float t = 0f; /* what the shark has had before is another matter */ void Hers() => _hers = ItemSpawner.Live.Where(i => i != null && i.Number >= 0 && (i.Aboard || CaptainHands.Own.Has(i))).Select(i => i.Number).ToHashSet(); Hers(); bool warned = false; while (v.Lost == lost && t < 200f) { if (State.Raft.Water > 0.9f) warned = true; Hers(); Press(false); if (t % 5f < Dt && Chart2.Dist(State.At, isle.At) < r - 8f) { v.PutLeg(isle.At + Chart2.Dir(dir) * r, 0f); Rest(2); Stand(0f, 0f, 0f); } t += Dt; }
        Check(v.Lost == lost + 1 && warned, $"{at}: the sea has her after {t:0} s"); Check(Body.Food <= 0.301f && Body.Water <= 0.301f, $"{at}: they are weak, {Body.Food} {Body.Water}"); Rest((int)(6f / Dt)); return t;
    }

    static void Building(int from, int to, params string[] mates)
    {
        _mates = mates;
        Using.Enabled = true; Dt = 1 / 30f; _more = LegMore.Making | LegMore.WashedUp | LegMore.Fire | LegMore.Crew | LegMore.Shark; SharkMemory.Always = false; var took = new List<float>(); int back = 0;
        for (int seed = from; seed < to; seed++)
        {
            string at = $"island {seed}"; CraftBook.Forget(); string[] haul = { "water", "hardtack", "hammer", "lantern", "barrel", "rope", "blanket", "cutlass", "limes" }; LoseHer(at, (uint)seed, seed * 83 % 360, haul, seed % 2 == 0 ? "cutlass" : null);
            // The price.
            Check(Raft.Current == null && !State.Frame.Any && Links.Raft == null, at + ": there is no raft"); string[] Left() => ItemSpawner.Live.Where(i => i != null && i.gameObject.activeInHierarchy && _hers.Contains(i.Number)).Select(i => i.Def.Id).ToArray(); var left = Left(); Check(left.SequenceEqual(seed % 2 == 0 ? new[] { "cutlass" } : new string[0]), $"{at}: only what was in the hands is left: {string.Join(" ", left)}"); Check(seed % 2 != 0 || Holds("cutlass"), at + ": and still there"); Check(State.Meals == 0 && State.Drinks == 0, $"{at}: no stores");
            var l = Isle.InverseTransformPoint(Feet); float h = Sea.Plan.Shape.Height(l.x, l.z); Check(h > 0f && h < 2.5f && !Me.InWater, $"{at}: on a beach, {h:0.0} up"); Check(!Run.MenuOpen && Run.State == RunState.Sea, at + ": and the run goes on"); Drop();
            // A few logs, tied: the smallest raft there is.
            if (mates.Length > 0) Check(State.Crew.Length > 1 && Chart2.Dist(State.Crew[1].At, Sea.Plan.OnChart(Feet)) < 60f && State.Crew[1].Phase != AshorePhase.Seated, $"{at}: Oda is ashore too, {State.Crew[1].Phase}"); float t = BuildOne(at, 3, mates.Length > 0); if (t < 0f) continue; took.Add(t); Check(Made("laid_log") && Made("tied_logs"), at + ": it is in the book"); back = Left().Count(h_ => h_ != "cutlass");
            // Out she goes, with one aboard, and rows.
            var side = Boat.position + Boat.right * 1.6f; Walk(side, 0.5f); Face(Boat.position); Wait(0.3f); if (Me.Focus?.Prompt != "Push off") { Walk(Boat.position - Boat.right * 1.6f, 0.5f); Face(Boat.position); Wait(0.3f); } var focus = Me.Focus; Check(focus != null && focus.Prompt == "Push off", $"{at}: she can be pushed off: {focus?.Prompt}"); float out_ = 0f; for (int go = 0; go < 6 && State.Aground; go++) { Face(Boat.position); for (int i = 0; i < 90 && State.Aground; i++) Step(default, false, true); Step(default); for (int i = 0; i < 200 && State.Aground; i++) Step(default); }
            Check(!State.Aground, $"{at}: afloat, {Raft.Current.transform.position} {Me.Focus?.Prompt}"); Wait(2f); Check(!Me.InWater && Raft.Current.Contains(Feet, 0.3f), $"{at}: and they are on her, {Boat.InverseTransformPoint(Feet)}"); var was = State.At; Stand(0f, -0.5f, 0f); for (; out_ < 25f; out_ += Dt) { _clock += Dt; Me.Rig.Yaw = Boat.eulerAngles.y; Row(true, new Vector2(0f, 1f)); } Row(false); Check(!Me.InWater, at + ": still aboard after rowing"); Check((State.At - was).magnitude > 3f || State.Aground, $"{at}: she moves, {(State.At - was).magnitude:0.0} m in 25 s"); Check(State.Raft.Mends == 0 && State.Frame.Logs == 3, $"{at}: three logs");
            // Water in her, out with cupped hands.
            Sea.Leg.Voyage.PutLeg(Sea.Plan.Island.At + Chart2.Dir(seed * 83 % 360) * (Sea.Plan.Island.Radius + 25f), 0f); Rest(2); Stand(0f, 0f, 0f); Sea.Leg.Voyage.Timbers.State.Water = 0.5f; Wait(0.3f); Check(Me.UseWords.StartsWith("Hold"), $"{at}: there is water to be got out: '{Me.UseWords}', holds {string.Join(" ", CaptainHands.Own.Held.Select(d => d.Id))}, {State.Raft.Water:0.00}, {Boat.InverseTransformPoint(Feet)}, water {Me.InWater}, paddles {Me.Paddling}"); float w0 = State.Raft.Water, b0 = _clock; Work("", 13f, () => false); Check(State.Raft.Water < w0 - 0.045f, $"{at}: out with it by hand, {w0:0.00} to {State.Raft.Water:0.00} in {_clock - b0:0} s"); Check(Made("bailing_hands"), at + ": and that is in the book");
            Console.WriteLine($"{at}: smallest raft in {t:0} s, {back} of {haul.Length} things washed up by then");
        }
        if (took.Count > 0) { took.Sort(); Console.WriteLine($"alone, {took.Count} islands: the smallest raft, from waking to the last knot, {took[0]:0} to {took[^1]:0} s, {took[took.Count / 2]:0} s in the middle; logs lay after {_laid.Average():0} s on average"); } if (_odaKnots.Count > 0) Console.WriteLine($"with Oda a knot takes {_odaKnots.Average():0.0} s on average, {_odaKnots.Min():0.0} at best");
        _more = LegMore.None; Using.Enabled = false; _mates = new string[0];
    }

    /// The ship's raft on the sand, some of her logs old or leaking beside them: a piece of driftwood each, by the real captain with the real button. "PaddleTests build renew".
    static void Renewing()
    {
        Using.Enabled = true; Dt = 1 / 30f; _more = LegMore.Making | LegMore.WashedUp | LegMore.Fire; var took = new List<float>();
        for (int seed = 1; seed < 5; seed++)
        {
            string at = $"island {seed}"; Aboard((uint)seed, "water"); var v = Sea.Leg.Voyage; var isle = Sea.Plan.Island; for (int i = 0; i < 4000 && !Sea.Leg.Shore.Ready; i++) Press(false); v.PutLeg(v.Beach(isle.At + Chart2.Dir(seed * 83) * (isle.Radius + 5f)), seed * 83); Rest(30); if (!Check(State.Aground, at + ": on the sand")) continue;
            var m = v.Timbers; m.Soak(0, 1500f); m.Soak(3, 900f); m.Soak(4, 500f); m.State.SetLeak(1, LeakStage.Runs); m.Wear = default; v.WearNow[1] = WearStage.Missing; v.TellRaft(); Rest(2); Check(State.Raft.Age(0) == LogAge.Mossy && State.Raft.Age(3) == LogAge.Dark && State.Raft.Age(4) == LogAge.Grey, at + ": old logs");
            foreach (int log in new[] { 0, 3, State.Frame.LeakLog(1) })
            {
                Drop(); Check(Fetch("driftwood") || Again(), at + ": driftwood"); var p = State.Frame.LogMid(log); Stand(0.6f, p.y + (p.y > 0f ? -0.45f : 0.45f), p.y > 0f ? 0f : 180f); Wait(0.3f); byte mends = State.Raft.Mends; string words = Me.UseWords; float t0 = _clock;
                Check(Work("", 8f, () => State.Raft.Mends != mends), $"{at}: a fresh log for {log}: '{words}' {Boat.InverseTransformPoint(Feet)} holds {string.Join(" ", CaptainHands.Own.Held.Select(d => d.Id))}"); took.Add(_clock - t0); Check(State.Raft.Age(log) == LogAge.Fresh && !CaptainHands.Own.Held.Any(d => d.Id == "driftwood"), $"{at}: {log} is new, and the wood is in it"); Wait(0.3f);
            }
            Check(State.Raft.Old == 1 << 8 && State.Wear.Bits == 0u && State.Raft.Open(1) == LeakStage.Dry && Made("fresh_log"), $"{at}: as good as new, {State.Raft.Old:x} {State.Wear.Bits:x} {State.Raft.Open(1)}"); Drop(); Wait(0.3f); Check(!Me.UseWords.Contains("resh"), at + ": and nothing more to change with empty hands");
        }
        bool Again() { for (int i = 0; i < 12; i++) { Wait(20f); if (Fetch("driftwood")) return true; } return false; }
        Console.WriteLine($"{took.Count} logs changed, {took.DefaultIfEmpty().Average():0.0} s each"); _more = LegMore.None; Using.Enabled = false;
    }

    /// The raft breaking up all round every island, near and far, pointing every way: it is always over in one step, on a beach one can walk on, the nearest there is. With the beach the game itself looks for.
    static void Wakes(int from, int to)
    {
        _more = LegMore.Making | LegMore.WashedUp | LegMore.Fire; int many = 0; double slowest = 0; var watch = new System.Diagnostics.Stopwatch();
        for (int s = from; s < to; s++)
        {
            IslandShape.Bigger = s % 3 == 2; Aboard((uint)s, "water"); for (int i = 0; i < 4000 && !Sea.Leg.Shore.Ready; i++) Press(false); if (!Check(Sea.Leg.Shore.Ready, $"island {s}: known")) continue; var plan = Sea.Plan; var game = Sea.Leg.Voyage.Beach;
            var v = Ahoy.AtSea.Voyage.ForLeg(plan, new[] { "water" }, new string[0], null, _more); var ship = new LegState(); v.Tell(ref ship); foreach (bool known in new[] { true, false })
            {
                foreach (float off in new[] { -200f, 0f, 1f, 6f, 25f, 80f, 200f, 600f, 3000f }) for (int bearing = 0; bearing < 360; bearing += 30) for (int heading = 0; heading < 360; heading += 45)
                {
                    v = Ahoy.AtSea.Voyage.ForLeg(plan, new[] { "water" }, new string[0], null, _more); if (known) v.Beach = game; var at = plan.Island.At + Chart2.Dir(bearing) * Mathf.Max(0f, plan.Island.Radius + off); v.PutLeg(at, heading); v.Timbers.Broken = true;
                    watch.Restart(); v.StepLeg(0.02f, default, default); slowest = Math.Max(slowest, watch.Elapsed.TotalMilliseconds); var now = new LegState(); v.Tell(ref now); var l = plan.Island.ToLocal(now.At); float h = plan.Shape.Height(l.x, l.y); string who = $"island {s}, {off:0} m off to {bearing}, pointing {heading}{(known ? "" : ", beaches not known yet")}";
                    Check(v.Lost == 1 && now.Frame.Sort == RaftSort.None && now.Aground, who + ": she is gone"); Check(h > 0f && !float.IsNaN(l.x), $"{who}: dry, {h:0.0} up"); if (known) { Check(Sea.Leg.Shore.Reached(l.x, l.y), $"{who}: where one can walk"); Check(Chart2.Dist(now.At, game(at)) < 0.01f, who + ": the nearest"); } many++;
                }
            }
        }
        IslandShape.Bigger = false; _more = LegMore.None; Console.WriteLine($"{many} break-ups on {to - from} islands, the slowest took {slowest:0.0} ms");
    }
    /// The whole of it as it is played, from the breaking up to standing on the beach: pointing away, near and far.
    static void WakesPlayed()
    {
        Using.Enabled = true; Dt = 1 / 30f; _more = LegMore.Making | LegMore.WashedUp | LegMore.Fire | LegMore.Shark; int k = 0; foreach (float off in new[] { 3f, 20f, 60f, 300f }) foreach (int heading in new[] { 0, 45, 90, 135, 180, 225, 270, 315 })
        {
            string at = $"played, {off:0} m off, pointing {heading}"; Aboard((uint)(k % 4 + 1), "water", "barrel"); var v = Sea.Leg.Voyage; var isle = Sea.Plan.Island; for (int i = 0; i < 4000 && !Sea.Leg.Shore.Ready; i++) Press(false); v.PutLeg(isle.At + Chart2.Dir(k++ * 67) * (isle.Radius + off), heading); Rest(2); Stand(0f, 0f, 0f); v.Timbers.Broken = true; for (int i = 0; i < 8f / Dt; i++) Press(false);
            var l = Isle.InverseTransformPoint(Feet); Check(v.Lost == 1 && Raft.Current == null && !Me.InWater && Sea.Plan.Shape.Height(l.x, l.z) > 0f && Mathf.Abs(l.y - Sea.Plan.Shape.Height(l.x, l.z)) < 0.6f, $"{at}: standing on a beach, {l}"); var was = Feet; for (int i = 0; i < 90; i++) { Me.Rig.Yaw = Mathf.Atan2(-l.x, -l.z) * Mathf.Rad2Deg + Isle.eulerAngles.y; Press(false, false, new Vector2(0f, 1f)); } Check(Level(Feet - was) > 1f, at + ": and can walk");
        }
        _more = LegMore.None; Using.Enabled = false;
    }

    /// From wherever they come round, on many islands: how far to the nearest place where logs can lie, and is it a way one can walk.
    static void Where(int from, int to)
    {
        var far = new List<float>(); int none = 0, spots = 0, dead = 0; for (int s = from; s < to; s++)
        {
            var plan = new LegPlan((uint)s); var shore = new LegShore(plan, null).Finish(); for (int a = 0; a < 360; a += 45)
            {
                var out_ = plan.Island.At + Chart2.Dir(a) * (plan.Island.Radius + 25f); var here = plan.Island.ToChart(shore.BeachBy(plan.Island.ToLocal(out_), new Vector2(1e5f, 0f))); float best = 999f;
                for (float r = 0f; r < 80f && best > 900f; r += 1f) for (int k = 0; k < 24; k++) if (plan.BuildAt(here + Chart2.Dir(k * 15f) * r, out var on, out _)) { best = Chart2.Dist(on, here); var s_ = new LegState { Frame = RaftFrame.Lost }; bool Offered(Vector2 p) => Ahoy.AtSea.Voyage.CanLay(plan, s_, p, out _, out _, out _); spots++; if (!Offered(on)) { dead++; bool by = false; for (int q = 0; q < 8 && !by; q++) by = Offered(on + Chart2.Dir(q * 45f)); Check(by, $"island {s}, {a}: offered from a step beside it"); } break; }
                if (best > 900f) none++; else far.Add(best); Check(best < 60f, $"island {s}, washed up from {a}: {best:0} m to where a raft can be laid");
            }
        }
        far.Sort(); Console.WriteLine($"{to - from} islands, {far.Count + none} places to wake: {none} with nowhere to build; the nearest place is {far[far.Count / 2]:0.0} m off in the middle, {far[(int)(far.Count * 0.95f)]:0.0} m for 95 of 100, {far[^1]:0.0} m at most; on {dead} of {spots} of those spots the log is only offered from a step to one side");
    }
}
