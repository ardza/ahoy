// Captains who build a raft on their own feet: they walk as fast as the real one does on sand, round what stands there, and hold the button as long as it takes. For how long it takes, alone and together.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ahoy.AtSea;
using Ahoy.Net;
using UnityEngine;
using RaftFrame = Ahoy.AtSea.RaftFrame;
namespace Ahoy
{
    static class BuildBot
    {
        static LegSea Sea => LegSea.Current; static Captain Me => Captain.Instance; static RaftFrame F => Sea.State.Frame; static IEnumerator _job; static float _dt, _since, _done = -1f; static readonly List<string> _said = new List<string>(); static int _step;
        const float Pace = 5.2f; static Transform Isle => Sea.Island.transform;
        /// Host: she is gone, and they come round on the beach.
        /// How many logs they lay before they stop. Four: as when both lay one at the same moment.
        public static int Want = 3;
        public static void Do(string[] a)
        {
            switch (a[1])
            {
                case "sink": { var v = Sea.Leg.Voyage; var isle = Sea.Plan.Island; v.PutLeg(isle.At + Chart2.Dir(float.Parse(a[2])) * (isle.Radius + 25f), 0f); v.Timbers.Broken = true; return; }
                case "go": _since = 0f; _done = -1f; _said.Clear(); _step = 0; _job = Work(); return;
                case "stop": _job = null; return;
            }
        }
        public static string Say() => $"{_done:0.0} {string.Join(", ", _said)}";
        public static void Tick(double dt) { _dt = (float)dt; if (_job == null || Sea == null) return; _since += _dt; if (_done < 0f && F.Sort == RaftSort.Logs && F.Floats) { _done = _since; _job = null; return; } if (!_job.MoveNext()) { _said.Add($"stopped after {_since:0}"); _job = null; } }
        static bool Holds(string id) => Me.Hands.Held.Any(d => d.Id == id);
        static bool FriendHolds(string id) => Duo.Friend != null && Duo.Friend.Held.Any(d => d.Id == id);
        static IEnumerable<ItemObject> Lying(string id) => ItemSpawner.Live.Where(i => i != null && i.Def.Id == id && i.gameObject.activeInHierarchy && !i.Held && !i.Aboard).OrderBy(i => Far(i.transform.position));
        static float Far(Vector3 p) => Far(p, Me.transform.position); static float Far(Vector3 a, Vector3 b) { a.y = b.y = 0f; return (a - b).magnitude; }
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += _dt) yield return null; }
        static IEnumerator Run_(IEnumerator e) { while (e.MoveNext()) yield return null; }

        /// Two of them don't run for the same thing: the one it is nearer to has it.
        static ItemObject Mine(string id)
        {
            foreach (var i in Lying(id)) { if (Duo.Friend != null && !FriendHolds(id) && Lying(id).Count() > 1 && Far(i.transform.position, Duo.Friend.transform.position) < Far(i.transform.position) && ReferenceEquals(Lying(id).OrderBy(k => Far(k.transform.position, Duo.Friend.transform.position)).First(), i)) continue; if (Way(Me.transform.position, i.transform.position) != null) return i; } return null;
        }
        static List<Vector3> Way(Vector3 a, Vector3 b)
        {
            const float G = 0.5f; var s = Sea.Plan.Shape; Vector3 la = Isle.InverseTransformPoint(a), lb = Isle.InverseTransformPoint(b); (int, int) Cell(Vector3 p) => (Mathf.RoundToInt(p.x / G), Mathf.RoundToInt(p.z / G)); var start = Cell(la); var end = Cell(lb);
            var cost = new Dictionary<(int, int), float> { [start] = 0f }; var back = new Dictionary<(int, int), (int, int)>(); var open = new PriorityQueue<(int x, int z), float>(); open.Enqueue(start, 0f);
            while (open.TryDequeue(out var c, out _) && cost.Count < 60000)
            {
                if (System.Math.Abs(c.x - end.Item1) + System.Math.Abs(c.z - end.Item2) <= 1) { var l = new List<Vector3> { b }; for (var q = c; q != start; q = back[q]) l.Add(Isle.TransformPoint(new Vector3(q.x * G, 0f, q.z * G))); l.Reverse(); return l; }
                float h0 = s.Height(c.x * G, c.z * G); for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
                {
                    if (dx == 0 && dz == 0) continue; var n = (c.x + dx, c.z + dz); float x = n.Item1 * G, z = n.Item2 * G, h = s.Height(x, z), d = G * Mathf.Sqrt(dx * dx + dz * dz); if (h < -0.5f || Mathf.Abs(h - h0) > d * 0.7f || Stands(x, z)) continue;
                    float w = cost[c] + d; if (cost.TryGetValue(n, out float had) && had <= w) continue; cost[n] = w; back[n] = c; open.Enqueue(n, w + G * Mathf.Sqrt((n.Item1 - end.Item1) * (n.Item1 - end.Item1) + (n.Item2 - end.Item2) * (n.Item2 - end.Item2)));
                }
            }
            return null;
        }
        static bool Stands(float x, float z) { foreach (var o in Sea.Plan.Shape.Props) { float t = LegShore.Thick(o); if (t > 0f && Chart2.Dist(new Vector2(o.At.x, o.At.z), new Vector2(x, z)) < t + 0.35f) return true; } return false; }
        static void Face(Vector3 to) { var d = to - Me.transform.position; d.y = 0f; if (d.sqrMagnitude > 1e-4f) Me.transform.rotation = Quaternion.LookRotation(d); }
        static IEnumerator Walk(Vector3 to, float close)
        {
            var way = Way(Me.transform.position, to); if (way == null) { _said.Add("no way"); yield break; } int i = 0; while (i < way.Count && Far(to) > close)
            {
                var p = Me.transform.position; var d = way[i] - p; d.y = 0f; if (d.magnitude < 0.3f) { i++; continue; } Face(way[i]); p += d.normalized * Mathf.Min(d.magnitude, Pace * _dt); var l = Isle.InverseTransformPoint(p); p.y = Isle.TransformPoint(new Vector3(l.x, Mathf.Max(Sea.Plan.Shape.Height(l.x, l.z), -0.4f), l.z)).y; Me.Put(p); yield return null;
            }
        }
        static IEnumerator Fetch(ItemObject it) { yield return null; var w = Walk(it.transform.position, 1.1f); while (w.MoveNext()) yield return null; Face(it.transform.position); w = Wait(0.2f); while (w.MoveNext()) yield return null; if (it != null && !it.Held && it.gameObject.activeInHierarchy) Me.Hands.Take(it); w = Wait(0.25f); while (w.MoveNext()) yield return null; }
        /// The button held down for as long as it says; what comes of it is waited for a moment.
        static IEnumerator Work_(string craft)
        {
            int n = Sea.Making.Fits(Me, Duo.Me, out _); if (n < 0 || Crafts.All[n].Id != craft) { _odd++; var o = Wait(0.3f); while (o.MoveNext()) yield return null; yield break; }
            var w = Wait(Sea.Making.Seconds(n, Me)); while (w.MoveNext()) yield return null; Sea.Ask(LegDeed.Make, n); w = Wait(0.4f); while (w.MoveNext()) yield return null; _said.Add($"{craft} {_since:0}");
        }
        static int _odd;

        static IEnumerator Work()
        {
            for (_odd = 0; ; _step++)
            {
                yield return null; int logs = F.Sort == RaftSort.Logs ? F.Logs : 0; var r = Raft.Current; IEnumerator go = null;
                if (Holds("driftwood"))
                {
                    if (logs >= Want) { Me.Hands.DropAll(Vector3.zero, false, 0f); continue; }
                    if (logs == 0)
                    {
                        // The first of two to get there lays it; the other brings theirs to it.
                        var from = Sea.Plan.OnChart(Me.transform.position); bool found = false; Vector3 on = default; for (float d = 0f; d < 60f && !found; d += 1f) for (int a = 0; a < 16 && !found; a++) if (Sea.Plan.BuildAt(from + Chart2.Dir(a * 22.5f) * d, out var b, out _)) { on = Sea.Plan.World(b); found = Way(Me.transform.position, on) != null; }
                        if (!found) yield break; var w = Walk(on, 0.7f); while (F.Sort != RaftSort.Logs && w.MoveNext()) yield return null; if (F.Sort == RaftSort.Logs) continue;
                    }
                    else if (r != null)
                    {
                        float x = logs * 0.25f + 1.3f; var side = r.transform.position + r.transform.right * (Far(r.transform.position + r.transform.right * x) < Far(r.transform.position - r.transform.right * x) ? x : -x); if (Way(Me.transform.position, side) == null) side = 2f * r.transform.position - side; go = Walk(side, 0.5f); while (go.MoveNext()) yield return null; Face(r.transform.position);
                    }
                    go = Wait(0.3f); while (go.MoveNext()) yield return null; if (F.Sort == RaftSort.Logs && F.Logs >= Want) continue; /* the friend was quicker with theirs */ go = Work_("laid_log"); while (go.MoveNext()) yield return null; continue;
                }
                // Knots, as soon as there is something to tie and rope for it.
                int left = 0; for (int j = 0; j < logs - 1; j++) for (int e = 0; e < 2; e++) if (!F.IsTied(j, e)) left++;
                if (Holds("rope") && r != null && left > 0)
                {
                    int bj = -1, be = 0; float best = 1e9f; for (int j = 0; j < logs - 1; j++) for (int e = 0; e < 2; e++) { if (F.IsTied(j, e) || !F.Next(j)) continue; float d = Far(Knot(r, j, e)); if (Duo.Friend != null && FriendHolds("rope") && left > 1 && Far(Knot(r, j, e), Duo.Friend.transform.position) < d) d += 5f; if (d < best) { best = d; bj = j; be = e; } }
                    var k = Knot(r, bj, be); go = Walk(k + r.transform.forward * (be == 0 ? 0.45f : -0.45f), 0.35f); while (go.MoveNext()) yield return null; Face(k); go = Wait(0.25f); while (go.MoveNext()) yield return null; if (F.IsTied(bj, be) || !F.Next(bj)) continue; go = Work_("tied_logs"); while (go.MoveNext()) yield return null; continue;
                }
                int need = Want - logs - (FriendHolds("driftwood") ? 1 : 0); bool ropeSeen = FriendHolds("rope") || FriendHolds("vine"); ItemObject it;
                if (Holds("vine")) { it = Lying("vine").FirstOrDefault(); if (it == null) { go = Wait(1f); while (go.MoveNext()) yield return null; continue; } go = Walk(it.transform.position, 0.8f); while (go.MoveNext()) yield return null; Face(it.transform.position); go = Wait(0.3f); while (go.MoveNext()) yield return null; go = Work_("rope"); while (go.MoveNext()) yield return null; continue; }
                // Together one sees to the logs and the other to the rope; alone the logs come first.
                bool forRope = !Holds("rope") && !ropeSeen && (need <= 0 || Alone == false && Duo.Me == 1);
                if (forRope) { it = Mine("rope") ?? Mine("vine"); if (it != null) { go = Fetch(it); while (go.MoveNext()) yield return null; continue; } }
                if (need > 0) { if (Holds("rope")) { /* it lies by the raft meanwhile */ } it = Mine("driftwood"); if (it != null) { go = Fetch(it); while (go.MoveNext()) yield return null; continue; } }
                go = Wait(0.5f); while (go.MoveNext()) yield return null;
            }
        }
        static Vector3 Knot(Raft r, int j, int e) { var p = F.KnotAt(j, e); return r.transform.TransformPoint(new Vector3(p.x, 0f, p.y)); }
        public static bool Alone;
    }
}
