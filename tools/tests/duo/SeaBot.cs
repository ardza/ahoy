// A captain at sea who plays by rote: paddles for whatever floats, lands, uses the island, and pushes off again. With the game's own prompts and paddling.
using System.Diagnostics;
using Ahoy.AtSea;
using Ahoy.Net;
using UnityEngine;
namespace Ahoy { public static class Look { public static Vector3? SunOverride; public static float? StormOverride, RainOverride; public static void Cut() { } } }
namespace Ahoy.AtSea
{
    /// The ground without its meshes: only where it is.
    public sealed class IslandView : MonoBehaviour
    {
        public Find Find { get; private set; } public IslandShape Shape { get; private set; } public bool Solid => true;
        public static IslandView Create(Find f, IslandShape shape, Transform parent)
        {
            var v = new GameObject("Island").AddComponent<IslandView>(); v.transform.SetParent(parent, false); v.transform.localPosition = new Vector3(f.At.x, 0f, f.At.y); v.transform.localRotation = Quaternion.Euler(0f, f.Facing, 0f); v.Find = f; v.Shape = shape; return v;
        }
        public void Watch(float d) { } public bool Work(Stopwatch c, double ms) => false;
    }
}
namespace Ahoy
{
    public sealed partial class Captain
    {
        public bool OnRaft => _raft; public static bool Idle; public int Used; public float Rowed; int _side = 1, _leg; float _seaWait, _seaTime; bool _row;
        internal static bool CanEat => true; internal static bool Eating => false; internal void Eat(BodyAct act, float kind, Vector3 at) { }
        internal void ClimbAboard() { transform.position = Raft.Current.transform.TransformPoint(new Vector3(0f, 0.05f, Duo.Me == 0 ? 0.5f : -0.5f)); _raft = true; Warps++; }
        void TellPaddle(ref CaptainState s) { if (!_row || Run.State != RunState.Sea) return; s.Act = (byte)BodyAct.Paddle; s.ActLength = _side > 0 ? 1f : 0f; }
        /// What the captain has been through: 0 at sea, 1 ashore, 2 back aboard and off again.
        public int Leg => _leg; public void AtSeaAgain() { _leg = 0; _corner = 0; _seaTime = 0f; Used = 0; Rowed = 0f; }
        static float Ground(Vector3 p) { var s = LegSea.Current; var l = s.Island.transform.InverseTransformPoint(p); return s.Plan.Shape.Height(l.x, l.z); }

        /// Each thing keeps the number it had at first, also when others are gone.
        static readonly System.Collections.Generic.Dictionary<LegThing, int> _number = new System.Collections.Generic.Dictionary<LegThing, int>(); static LegSea _numbered;
        internal bool TryUse_(string words) { foreach (var t in LegSea.Current.GetComponentsInChildren<LegThing>()) t.CanUse(this); /* what it says may have changed */ return TryUse(words); }
        bool TryUse(string words)
        {
            // Both go for the first few floating things at once, and share out the rest.
            if (_numbered != LegSea.Current) { _numbered = LegSea.Current; _number.Clear(); }
            foreach (var t in LegSea.Current.GetComponentsInChildren<LegThing>()) if (!_number.ContainsKey(t)) _number[t] = _number.Count + 1;
            foreach (var t in LegSea.Current.GetComponentsInChildren<LegThing>()) if (_number[t] is var k && (words != null || k < 3 || Duo.Friend == null || k % 2 == Duo.Me) && (words == null || t.Prompt == words) && t.CanUse(this) && (t.PromptPoint - transform.position).magnitude < Mathf.Max(2.6f, t.Reach + 1f)) { t.Use(this); Used++; _seaWait = 0.5f; return true; }
            return false;
        }

        /// Off without waiting for the friend; and back to the beach again.
        public void RowOff() { ClimbAboard(); LegSea.Current.Ask(LegDeed.PushOff); _leg = 2; _corner = 0; _seaTime = 0f; } public void RowBack() { _leg = 0; _corner = 0; }
        bool _second; int _corner;
        /// Not through the island: a raft built on another beach than the one they landed on has it in between.
        static Vector2 Around(Find isle, Vector2 at, Vector2 to)
        {
            var c = isle.At; Vector2 a = at - c, d = to - at; float keep = isle.Radius + 4f, k = Mathf.Clamp01(-Vector2.Dot(a, d) / Mathf.Max(0.01f, d.sqrMagnitude)); if (k <= 0f || (a + d * k).magnitude > keep) return to;
            float from = Chart2.Heading(a), turn = Mathf.DeltaAngle(from, Chart2.Heading(to - c)); return c + Chart2.Dir(from + (a.magnitude < keep ? 0f : Mathf.Clamp(turn, -30f, 30f))) * (keep + 14f);
        }
        /// Out from the beach, round the shoulder of the first island and across, by way of what floats there.
        Vector2 Onward(LegSea sea)
        {
            ref var s = ref sea.State; var p = sea.Plan; var out_ = p.Island.ToChart(p.Shape.Landing + new Vector2(0f, -24f)); if (_seaTime > 0f && _corner == 0) _corner = 1; if (_corner == 1 && (Chart2.Dist(s.At, out_) < 10f || Chart2.Dist(s.At, p.Island.ToChart(p.Shape.Landing)) > 38f)) _corner = 2; if (_corner == 2 && Chart2.Dist(s.At, p.Corner) < 12f) _corner = 3;
            if (_corner == 1) return out_; if (_corner == 2) return p.Corner; var to = p.Other.At; float far = Chart2.Dist(s.At, to); for (int i = LegPlan.PieceCount; i < s.PieceCount; i++) { var q = p.PieceAt(i, s.Time); if (s.Pieces[i].Bit == LegBit.Afloat && Chart2.Dist(q, to) < far - 1f && Chart2.Dist(q, s.At) < 60f) return q; } return to;
        }

        Vector3 Sail(ref Vector3 p, float dt)
        {
            var sea = LegSea.Current; if (sea == null) return default; ref var s = ref sea.State; if (Raft.Current == null) return default; var raft = Raft.Current.transform; _seaWait -= dt; _seaTime += dt; _row = false;
            if (Sharking(ref p, dt, out var swims)) return swims;
            if (Idle) { sea.Row(_raft, false, 0, 0f, 0f); return default; }
            // At the second island everything begins again. Its rock is steep: they stay on the sand there.
            if (sea.Plan.AtSecond && !_second) { _second = true; _leg = 0; _seaTime = 0f; } else if (!sea.Plan.AtSecond) _second = false;
            if (_raft && _leg != 1)
            {
                if (_seaWait <= 0f && !s.Aground && TryUse(null)) { sea.Row(true, false, 0, 0f, 0f); return default; }
                if (s.Aground && _leg == 0) { sea.Row(true, false, 0, 0f, 0f); _leg = 1; _seaTime = 0f; }
                else
                {
                    // One to each side. Ahead lies whatever still floats and isn't behind, and then the island.
                    _side = Duo.Me == 0 ? -1 : 1; var to = sea.Plan.Island.At; float best = 1e9f;
                    if (_leg == 0 && !sea.Plan.AtSecond) for (int i = 0; i < LegPlan.PieceCount; i++) if (s.Pieces[i].Bit == LegBit.Afloat) { var q = sea.Plan.PieceAt(i, s.Time); float d = Chart2.Dist(q, s.At); if (d < best && Chart2.Dist(q, sea.Plan.Island.At) < Chart2.Dist(s.At, sea.Plan.Island.At) + 2f) { best = d; to = q; } }
                    if (_leg == 2) to = sea.Plan.Other != null && !sea.Plan.AtSecond ? Around(sea.Plan.Island, s.At, Onward(sea)) : s.At * 2f - to;
                    LegMotion.Aim((to - s.At).normalized, s.Heading, out float push, out float turn); sea.Row(true, true, _side, push, turn); _row = true; Rowed += dt; return default;
                }
            }
            sea.Row(_raft, false, 0, 0f, 0f); if (Fetching(ref p, dt, out var fetch)) return fetch;
            var home = raft.TransformPoint(new Vector3(0f, 0f, Duo.Me == 0 ? 0.5f : -0.5f));
            if (_leg == 0 || _leg == 2) { if ((home - p).magnitude < 2.5f) { ClimbAboard(); p = transform.position; return default; } return To(p, home, 4f); }
            // Ashore: to the spring and the fruit, then home, and the first one there shoves off when the other is aboard.
            if (_seaTime < 25f)
            {
                var spots = sea.Plan.Spots; if (spots.Length == 0) return default; var spot = sea.Island.transform.TransformPoint(sea.Plan.Shape.Spots[spots[((int)(_seaTime / 8f) + Duo.Me) % spots.Length]].At);
                if (_seaWait <= 0f && !_raft) TryUse("Drink"); if (_seaWait <= 0f && !_raft) TryUse("Eat fruit"); return To(p, spot, 6f);
            }
            if (!s.Aground) { _leg = 2; return default; }
            var other = Duo.Friend; bool last = other == null || other.Aboard;
            var side = raft.TransformPoint(new Vector3(0f, 0f, Duo.Me == 0 ? 2.3f : -2.3f));
            if (!_raft && last && _seaTime > 32f && _seaWait <= 0f && (side - p).magnitude < 3.5f && TryUse("Push off")) { _leg = 2; p = transform.position; return default; }
            if (_seaTime > 36f && Duo.Me == 1) { if ((home - p).magnitude < 2.6f) { ClimbAboard(); p = transform.position; return default; } return To(p, home, 5f); }
            return (side - p).magnitude > 1f ? To(p, side, 5f) : default;
        }
    }
}
