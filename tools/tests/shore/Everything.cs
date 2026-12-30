// The whole of the bigger island by one captain and by two at once: every place seen, everything there is fetched, and off again. And nowhere on it that one can get into but not out of.
using System;
using System.Collections.Generic;
using System.Linq;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

static partial class Program
{
    /// A captain with a body, hands and an errand. Everything in Program goes by whose turn it is.
    sealed class Walker { public CaptainMotor M; public CaptainHands Hands; public Transform T; public int Who; public IEnumerator<Vector3> Does; public bool Done; public float Walked, Idle; public int Fetched; public string Busy = ""; }
    static Walker Mate; static Captain Bot;
    static void As(Walker w) { M = w.M; Hands = w.Hands; T = w.T; ShipProbe.Self = T; if (Bot != null) Bot.transform.position = T.position; }
    static Walker Second()
    {
        if (Mate != null) return Mate; var own = CaptainHands.Own; var body = new GameObject("second walker"); var cc = body.AddComponent<CharacterController>(); Mate = new Walker { M = new CaptainMotor(cc), Hands = new CaptainHands(cc), T = body.transform, Who = 1 }; var limbs = new GameObject("body").transform; limbs.SetParent(Mate.T, false); Mate.Hands.Attach(new CaptainStandIn(limbs));
        typeof(CaptainHands).GetProperty("Own").SetValue(null, own); return Mate;
    }

    enum Errand { See, Drink, Eat, Dig, Fetch }
    sealed class Job { public Errand Kind; public Vector3 At; public ItemObject Item; public int Spot, Cairn; public string Name; }

    /// To the island with nothing on the way there, and then the day ashore.
    static void Whole(string at, int captains)
    {
        M.Warp(Boat.TransformPoint(new Vector3(0.2f, 0.03f, 0.35f)), 0f); Side = 1; float t = 0f;
        for (; !Sea.State.Aground && t < 400f; t += Dt) { LegMotion.Aim((Sea.Plan.Island.At - Sea.State.At).normalized, Sea.State.Heading, out float push, out float turn); Frame(Vector3.zero, false, push, turn); }
        for (t = 0f; t < 12f; t += Dt) Frame(Vector3.zero); if (!Check(Sea.State.Aground && M.OnRaft && Sea.Plan.Cairns.Ready, at + ": landed")) return; if (captains == 1) Traps(at); Everything(at, captains);
    }

    /// All there is to do ashore, shared out as people would: each to what is nearest.
    static void Everything(string at, int captains)
    {
        at += captains == 1 ? ", alone" : ", two of them"; var isle = Sea.Island.transform; var shape = Sea.Plan.Shape; var first = new Walker { M = M, Hands = Hands, T = T }; var all = new List<Walker> { first }; if (captains == 2) all.Add(Second());
        foreach (var w in all) { As(w); w.Done = false; w.Walked = w.Fetched = 0; while (Hands.Active != null) Hands.Drop(Hands.Active, Vector3.zero, false); M.Warp(Boat.TransformPoint(new Vector3(w.Who == 0 ? 0.2f : -0.3f, 0.03f, 0.35f)), 0f); _fresh = true; }
        var todo = new List<Job>(); var body = Sea.Leg.Voyage.Body; body.Food = body.Water = 0.2f; int seen = 0, places = 0, stowed = Raft.Current.Cargo.Count, ate = 0, drank = 0;
        for (int i = 0; i < shape.Spots.Count; i++) { var sp = shape.Spots[i]; if (sp.Kind == SpotKind.Store) continue; places++; int n = Array.IndexOf(Sea.Plan.Spots, i); todo.Add(new Job { Kind = sp.Kind == SpotKind.Fruit && n >= 0 ? Errand.Eat : sp.Kind == SpotKind.Spring ? Errand.Drink : Errand.See, At = isle.TransformPoint(sp.At), Spot = n, Name = sp.Kind.ToString() }); }
        var lie = ItemSpawner.Live.Where(i => i != null && i.Number >= 0 && i.gameObject.activeInHierarchy && !i.Aboard && !i.Held).ToList(); foreach (var i in lie) todo.Add(new Job { Kind = Errand.Fetch, Item = i, Name = i.Def.Id }); int things = lie.Count;
        if (Sea.State.Cairns[Sea.Plan.Cairns.Right] < LegState.Dug) { todo.Add(new Job { Kind = Errand.Dig, At = isle.TransformPoint(Sea.Plan.Cairns.Cairns[Sea.Plan.Cairns.Right].At), Name = "cairn" }); things++; }
        Vector3 Where(Job j) => j.Item != null ? j.Item.transform.position : j.At;
        LegThing Prompt(string words) => Sea.GetComponentsInChildren<LegThing>(true).Where(t => t.Prompt == words).OrderBy(t => (t.PromptPoint - T.position).sqrMagnitude).First();
        bool Usable(string words, out string why) { var t = Prompt(words); float off = (t.PromptPoint - (T.position + Vector3.up * 0.9f)).magnitude; bool can = t.CanUse(Bot); why = $"{off:0.0} m from it, can {can}"; return can && off < t.Reach + 0.35f; }

        IEnumerable<Vector3> Walk(Walker w, Func<Vector3> to, float close, string what)
        {
            var goal = to(); var road = Road(T.position, goal); if (!Check(road != null, $"{at}: a way to {what}, from {By(T.position)} to {By(goal)}{Pocket(goal)}")) yield break; int n = 0; while (n < road.Count - 1 && Raft.Current.Contains(road[n], 0.1f)) n++;
            var was = T.position; float still = 0f, round = 0f, way = 80f, t = 0f; int tries = 0;
            for (; t < 120f; t += Dt)
            {
                if (Flat(T.position - goal).magnitude < close) { w.Walked += t; yield break; } while (n < road.Count - 1 && Flat(road[n] - T.position).magnitude < 0.3f) n++;
                if ((round -= Dt) > 0f) { yield return Quaternion.Euler(0f, way, 0f) * Toward(road[n]); continue; }
                still = M.OnRaft && (T.position - was).magnitude < 0.2f * Dt ? still + Dt : 0f; was = T.position; if (still > 0.4f) { still = 0f; tries++; round = 0.5f + 0.3f * (tries % 4); way = (tries % 2 == 0 ? 1f : -1f) * (70f + 37f * (tries % 5)); }
                yield return Toward(road[n]);
            }
            Check(false, $"{at}: walking to {what}, stopped {Flat(T.position - goal).magnitude:0.0} m short, {By(T.position)}, next {road[n] - T.position}, on raft {M.OnRaft}, swimming {M.Swimming}, v {M.Velocity}"); w.Walked += t;
        }
        // Straight at her, and round whatever rock is in the way, as anyone would.
        IEnumerable<Vector3> Aboard()
        {
            float round = 0f, held = 0f, side = 1f; for (float t = 0f; t < 12f && !M.OnRaft; t += Dt) { if ((round -= Dt) > 0f) { yield return Quaternion.Euler(0f, 80f * side, 0f) * Toward(Boat.position); continue; } var was = T.position; yield return Toward(Boat.position); held = Flat(T.position - was).magnitude < 1f * Dt ? held + Dt : 0f; if (held > 0.3f) { held = 0f; round = 0.6f; side = -side; Note("steps round a rock beside the raft", 1f); } }
        }
        IEnumerable<Vector3> Home(Walker w)
        {
            foreach (var v in Walk(w, Beside, 0.8f, "the raft")) yield return v; float t = 0f; foreach (var v in Aboard()) yield return v; Check(M.OnRaft, $"{at}: aboard with {string.Join(" and ", Hands.Held.Select(d => d.Id))}, {By(T.position)}");
            while (Hands.Active != null) { var i = Hands.Active; Hands.Drop(i, Vector3.zero, M.OnRaft); for (t = 0f; t < 0.4f; t += Dt) yield return Vector3.zero; if (Check(i.Aboard && Sea.Leg.Voyage.Has(i.Def.Id), $"{at}: {i.Def.Id} stowed")) w.Fetched++; }
        }
        IEnumerator<Vector3> Day(Walker w)
        {
            while (true)
            {
                bool full = Hands.TwoHanded || Hands.Held.Count >= 2; var j = todo.Where(x => x.Kind != Errand.Dig || w.Who == 0).Where(x => x.Kind != Errand.Fetch || !full && (Hands.Held.Count == 0 || x.Item.Def.Size == ItemSize.Small)).OrderBy(x => Flat(Where(x) - T.position).magnitude).FirstOrDefault();
                // With the hands full, or when home is nearer than anything else: put it down there first.
                if (Hands.Held.Count > 0 && (full || j == null || Flat(Boat.position - T.position).magnitude < Flat(Where(j) - T.position).magnitude)) { w.Busy = "home with " + string.Join(" and ", Hands.Held.Select(d => d.Id)); foreach (var v in Home(w)) yield return v; continue; }
                if (j == null) { if (todo.Count == 0) break; yield return Vector3.zero; continue; } // the other is still digging
                todo.Remove(j); w.Busy = j.Name; string why;
                foreach (var v in Walk(w, () => Clear(Where(j)), j.Kind == Errand.Fetch ? (Flat(Clear(Where(j)) - Where(j)).magnitude > 0.05f ? 0.35f : 1.2f) : j.Kind == Errand.Dig ? 1.1f : 0.7f, j.Name)) yield return v;
                switch (j.Kind)
                {
                    case Errand.See: seen++; break;
                    case Errand.Drink: seen++; Check(Usable("Drink", out why), $"{at}: can drink there, {why}"); Check(Sea.Leg.Do(new LegAsk { Deed = LegDeed.Spot, Which = (byte)j.Spot }, w.Who), at + ": drinks"); drank++; for (float t = 0f; t < 2f; t += Dt) yield return Vector3.zero; break;
                    case Errand.Eat: seen++; body.Food = 0.2f; Check(Usable("Eat fruit", out why), $"{at}: can eat fruit there, {why}, {By(T.position)}"); Check(Sea.Leg.Do(new LegAsk { Deed = LegDeed.Spot, Which = (byte)(j.Spot | w.Who << 4) }, w.Who), at + ": eats"); ate++; for (float t = 0f; t < 2f; t += Dt) yield return Vector3.zero; break;
                    case Errand.Dig:
                        int right = Sea.Plan.Cairns.Right; for (float t = 0f; t < 6f && Sea.State.Cairns[right] < LegState.Dug; t += Dt) { Sea.Dig(right); yield return Vector3.zero; } for (float t = 0f; t < 0.5f; t += Dt) yield return Vector3.zero;
                        var found = ItemSpawner.Live.FirstOrDefault(i => i != null && i.Number == Sea.Leg.Voyage.InChest && i.gameObject.activeInHierarchy && !i.Aboard && !i.Held); if (Check(found != null, at + ": something in the chest")) todo.Add(new Job { Kind = Errand.Fetch, Item = found, Name = found.Def.Id }); break;
                    case Errand.Fetch: Check(Flat(T.position - j.Item.transform.position).magnitude < 1.35f && Hands.Take(j.Item), $"{at}: {j.Name} taken up, {Flat(T.position - j.Item.transform.position).magnitude:0.0} m from it, held {j.Item.Held}, {By(j.Item.transform.position)}"); break;
                }
            }
            w.Busy = "off"; foreach (var v in Home(w)) yield return v;
        }

        foreach (var w in all) w.Does = Day(w); float day = 0f;
        for (; day < 1500f && all.Any(w => !w.Done); day += Dt)
        {
            if (Show && (int)(day / 20f) != (int)((day - Dt) / 20f)) Console.WriteLine($"   {day:0}: {string.Join(" and ", all.Select(w => w.Busy + " " + By(w.T.position)))}, {todo.Count} left, {Environment.TickCount64 / 1000}");
            Sea.Row(true, false, 0, 0f, 0f); Engine.Frame(Dt); if (Engine.Errors.Count > 0) { Check(false, $"{at}: {Engine.Errors[0]}"); Engine.Errors.Clear(); }
            foreach (var w in all) { As(w); var wish = Vector3.zero; if (!w.Done) { if (w.Does.MoveNext()) wish = w.Does.Current; else w.Done = true; } M.Tick(new CaptainMotor.Order { Wish = wish, LoadSpeed = Hands.Speed, Burden = Hands.Burden, CanJump = Hands.Burden < 0.9f }, Dt); Hands.Follow(Dt); }
        }
        Check(all.All(w => w.Done), $"{at}: done with it all, still at {string.Join(" and ", all.Select(w => w.Busy))}, left {string.Join(" ", todo.Select(j => j.Name))}"); Check(seen == places, $"{at}: {seen} of {places} places seen"); Check(all.Sum(w => w.Fetched) == things && Raft.Current.Cargo.Count == stowed + things, $"{at}: {all.Sum(w => w.Fetched)} of {things} things aboard, she had {stowed} and has {Raft.Current.Cargo.Count}");
        Check(!ItemSpawner.Live.Any(i => i != null && i.Number >= 0 && i.gameObject.activeInHierarchy && !i.Aboard), at + ": nothing left lying"); Note($"minutes for all of it, {captains}", day / 60f); Note($"things to fetch, {captains}", things);
        // The last one off the sand gives her a shove; both are on her.
        if (captains == 2) { As(Mate); Check(M.OnRaft, at + ": the second is aboard before they go"); } As(first); for (float t = 0f; t < 4f && M.OnRaft; t += Dt) Frame(Toward(isle.position)); Sea.Ask(LegDeed.PushOff); M.ClimbAboard();
        for (float t = 0f; t < 6f; t += Dt) { LegMotion.Aim((Sea.State.At - Sea.Plan.Island.At).normalized, Sea.State.Heading, out float push, out float turn); Frame(Vector3.zero, false, push, turn); if (captains == 2) { As(Mate); M.Tick(new CaptainMotor.Order { LoadSpeed = 1f }, Dt); Hands.Follow(Dt); } As(first); }
        Check(!Sea.State.Aground && M.OnRaft && (captains == 1 || Mate.M.OnRaft), $"{at}: afloat again with everybody, {M.OnRaft}{(captains == 2 ? " " + Mate.M.OnRaft : "")}"); Note("pieces aboard at the end", Raft.Current.Cargo.Count);
    }

    /// The ground around a place that nothing leads to, a metre a number: heights in half metres, # what stands there.
    static string Pocket(Vector3 at)
    {
        var s = Sea.Plan.Shape; var l = Sea.Island.transform.InverseTransformPoint(at); string w = "\n"; for (float z = l.z + 12f; z >= l.z - 12f; z -= 1f) { for (float x = l.x - 14f; x <= l.x + 14f; x += 1f) w += Ground.Stands(s, x, z, 0.45f) > -50f ? "  #" : $"{MathF.Round(s.Height(x, z) * 2f),3:0}"; w += "\n"; } return w;
    }

    /// Everywhere that can be walked into from the beach can be walked out of again, by the way the body climbs. Where the ground says no, a real captain tries, jumping too.
    static void Traps(string at)
    {
        const float G = 0.4f; var s = Sea.Plan.Shape; int R = (int)(62f / G), N = 2 * R + 1; var h = new float[N, N]; for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) { float x = (i - R) * G, z = (j - R) * G; float y = s.Height(x, z); h[i, j] = Ground.Stands(s, x, z, 0.36f) > -50f ? 1000f : Mathf.Max(y, -1.2f); }
        (int, int)[] near = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };
        bool Step(int a, int b, int c, int d) { float up = h[c, d] - h[a, b], run = G * (a != c && b != d ? 1.414f : 1f); return h[c, d] < 900f && up < run * 1.35f; } // a little less than the body can
        var land = Sea.Island.transform.InverseTransformPoint(Beside()); (int, int) from = ((int)MathF.Round(land.x / G) + R, (int)MathF.Round(land.z / G) + R); for (int r = 1; r < 12 && h[from.Item1, from.Item2] > 900f; r++) for (int d = 0; d < 8 && h[from.Item1, from.Item2] > 900f; d++) { var c = (from.Item1 + r * near[d].Item1, from.Item2 + r * near[d].Item2); if (h[c.Item1, c.Item2] < 900f) from = c; } // not in a rock by the raft
        bool[,] Flood(bool back) { var got = new bool[N, N]; var q = new Queue<(int, int)>(); q.Enqueue(from); got[from.Item1, from.Item2] = true; while (q.Count > 0) { var (a, b) = q.Dequeue(); foreach (var (dx, dz) in near) { int c = a + dx, d = b + dz; if (c < 0 || d < 0 || c >= N || d >= N || got[c, d] || h[c, d] > 900f || !(back ? Step(c, d, a, b) : Step(a, b, c, d))) continue; got[c, d] = true; q.Enqueue((c, d)); } } return got; }
        var into = Flood(false); var home = Flood(true); int walk = 0, traps = 0, bad = 0; string where = null; var tried = new bool[N, N];
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) if (into[i, j])
                {
                    walk++; if (home[i, j]) continue; traps++; if (tried[i, j]) continue; for (int a = -3; a <= 3; a++) for (int b = -3; b <= 3; b++) if (i + a >= 0 && j + b >= 0 && i + a < N && j + b < N) tried[i + a, j + b] = true;
                    var p = Sea.Island.transform.TransformPoint(new Vector3((i - R) * G, h[i, j] + 0.1f, (j - R) * G)); bool free = false;
                    for (int d = 0; d < 16 && !free; d++) { M.Warp(p, 0f); _fresh = true; var way = Quaternion.Euler(0f, d * 22.5f, 0f) * Vector3.forward; bool jump = false; for (float t = 0f; t < 2.5f && !free; t += Dt) { jump = !jump && M.Grounded && d % 2 == 1; M.Tick(new CaptainMotor.Order { Wish = way, JumpDown = jump, JumpHeld = true, LoadSpeed = 1f, CanJump = true }, Dt); var l = Sea.Island.transform.InverseTransformPoint(T.position); int c = (int)MathF.Round(l.x / G) + R, e = (int)MathF.Round(l.z / G) + R; free = c < 0 || e < 0 || c >= N || e >= N || home[c, e]; } }
                    if (!free) { bad++; where ??= By(p); }
                }
        Check(bad == 0, $"{at}: {bad} places to get into and not out of, such as {where}"); Note("places on foot, thousands", walk / 1000f); Note("of them, ones to climb or jump out of", traps);
        // The stream: into it from one side and out at the other, all the way down.
        if (s.Stream == null) return; int over = 0, not = 0; string there = null;
        for (int i = 0; i + 1 < s.Stream.P.Length; i++)
        {
            Vector3 a = s.Stream.P[i], b = s.Stream.P[i + 1], along = Flat(b - a).normalized, across = new Vector3(along.z, 0f, -along.x); if (Flat(b - a).magnitude < 0.01f || i % 3 != 0) continue;
            foreach (float side in new[] { -1f, 1f })
            {
                var p = a + across * side * 2.6f; var q = a - across * side * 2.6f; p.y = s.Height(p.x, p.z); q.y = s.Height(q.x, q.z); if (p.y < 0.2f || q.y < 0.2f || MathF.Abs(p.y - q.y) > 1.6f || Enumerable.Range(0, 27).Any(k => Ground.Stands(s, p.x + (q.x - p.x) * k / 26f, p.z + (q.z - p.z) * k / 26f, 0.4f) > -50f)) continue;
                M.Warp(Sea.Island.transform.TransformPoint(p + Vector3.up * 0.1f), 0f); _fresh = true; var to = Sea.Island.transform.TransformPoint(q); float t = 0f; for (; t < 4f && Flat(T.position - to).magnitude > 0.3f; t += Dt) M.Tick(new CaptainMotor.Order { Wish = Toward(to), LoadSpeed = 1f, CanJump = true }, Dt); if (t < 4f) { over++; Note("s straight over the stream, 5.2 m", t); } else { not++; there ??= $"{By(T.position)} heading {to - T.position}"; }
            }
        }
        Check(over > 5 && not == 0, $"{at}: over the stream {over} times, {not} times not, such as {there}");
        M.Warp(Boat.TransformPoint(new Vector3(0.2f, 0.03f, 0.35f)), 0f); _fresh = true; Frame(Vector3.zero);
    }
}
