// A captain ashore who carries washed-up things to the raft, not always well: throws some at it, throws some away, puts some down, and goes for what the other goes for.
using System.Linq;
using Ahoy.AtSea;
using Ahoy.Net;
using UnityEngine;
namespace Ahoy
{
    public sealed partial class Captain
    {
        /// Fetching things; and standing still with whatever is in the hands.
        public const float DigStroke = 0.95f; public static bool Gather, Still, Astray; public static int DigAt = -1; public int Picked, Beaten, Flung, Laid; ItemObject _want; int _plan; float _stuck;

        bool Fetching(ref Vector3 p, float dt, out Vector3 go)
        {
            go = default;
            if (DigAt >= 0 && _leg == 1)
            {
                var s = LegSea.Current; var c = s.Leg.Plan.Cairns; if (!c.Ready || s.State.Cairns[DigAt] >= LegState.Dug) return true;
                var at = s.Island.transform.TransformPoint(c.Cairns[DigAt].At) + Vector3.right * (Duo.Me == 0 ? 0.8f : -0.8f); if ((at - p).magnitude > 1.5f) { p = at + Vector3.up * 0.3f; Warps++; return true; }
                s.Dig(DigAt); return true;
            }
            if (Still) return true; if (!Gather || _leg != 1) return false; var raft = Raft.Current.transform; _wait -= dt; _stuck += dt;
            var held = Hands.Active;
            if (held != null && (Hands.TwoHanded || Hands.Held.Count > 1 || _want == null))
            {
                if (_plan == 0) { _plan = 1 + _rng.Next(Astray ? 3 : 10); _stuck = 0f; }
                if (_plan == 1) { Hands.Drop(held, _v, _raft); Laid++; _plan = 0; _wait = 0.5f; return true; }
                if (_plan == 2) { Fling(held, p + new Vector3(_rng.Next(-5, 6), 0f, _rng.Next(-5, 6))); return true; }
                if (_plan == 3) { var sea = LegSea.Current; var out_ = p - sea.Island.transform.position; out_.y = 0f; var far = sea.Island.transform.position + out_.normalized * 60f; if (Ground(p) > 0.1f && _stuck < 12f) { go = To(p, far); return true; } Fling(held, p + out_.normalized * 6f); return true; }
                float off = (raft.position - p).magnitude;
                if (_plan < 7 && off < 5.5f && off > 3f && _wait <= 0f) { Fling(held, raft.position + Vector3.up * Up(held.Def)); return true; }
                if (_raft) { if (_wait > 0f) return true; Hands.Drop(held, _v, true); _wait = 0.3f; if (Hands.Active == null) { _plan = 0; p = raft.TransformPoint(new Vector3(3.5f, 1f, 0f)); p.y = Mathf.Max(p.y, Ground(p)); Warps++; } return true; }
                if (off < 2.2f) { ClimbAboard(); p = transform.position; return true; }
                go = To(p, raft.position); return true;
            }
            if (_want != null && (!Duo.Free(_want) || _want.Held || _want.Aboard || !_want.gameObject.activeInHierarchy)) _want = null;
            if (_want == null)
            {
                // Most often the one nearest the raft, which is what the other will go for too.
                float best = 1e9f; bool mine = _rng.Next(3) == 0; foreach (var i in ItemSpawner.Live) if (i != null && !i.Aboard && !i.Held && i.gameObject.activeInHierarchy && Duo.Free(i)) { float d = (i.transform.position - (mine ? p : raft.position)).magnitude; if (d < best) { best = d; _want = i; } }
                _stuck = 0f; if (_want == null) { if (_raft) { p = raft.TransformPoint(new Vector3(3.5f, 1f, 0f)); p.y = Mathf.Max(p.y, Ground(p)); Warps++; } return true; }
            }
            var to = _want.transform.position - p; to.y = 0f; if (_stuck > 20f) { p = _want.transform.position + Vector3.up * 0.2f; Warps++; _stuck = 0f; return true; }
            if (to.magnitude > 0.8f) { go = To(p, _want.transform.position); return true; }
            if (Hands.Take(_want)) Picked++; else Beaten++; _want = null; _plan = 0; _wait = 0.2f; return true;
        }
        /// Straight there, wherever it is, and take it.
        public void Snatch(int number) { var i = ItemSpawner.Live.FirstOrDefault(x => x != null && x.Number == number && x.gameObject.activeInHierarchy); if (i == null || i.Held || i.Aboard) return; transform.position = i.transform.position + Vector3.right * (Duo.Me == 0 ? 0.6f : -0.6f) + Vector3.up * 0.3f; Warps++; if (Hands.Take(i)) Picked++; else Beaten++; }
        /// Off the raft from wherever they stand, by the game's own hands; and all of it back.
        public void TakeOff(int number) { var i = ItemSpawner.Live.FirstOrDefault(x => x != null && x.Number == number && x.gameObject.activeInHierarchy); if (i != null && !i.Held && i.Aboard) Hands.Take(i); }
        /// What kneeling down to paddle and getting up again does with what is in the hands.
        readonly System.Collections.Generic.List<ItemObject> _laid = new System.Collections.Generic.List<ItemObject>();
        public void Kneel() => Hands.LayDown(_laid); public string GetUp() => Hands.HandsBusy ? "busy" : Hands.TakeBack(_laid) + "";
        public void StowAll() { while (Hands.Active != null) Hands.Drop(Hands.Active, _v, true); }
        public void Empty(bool thrown) { while (Hands.Active != null) if (thrown) Fling(Hands.Active, transform.position + new Vector3(4f, 0f, 3f)); else Hands.Drop(Hands.Active, _v, false); }
        void Fling(ItemObject it, Vector3 aim) { var from = transform.position + Vector3.up * 1.3f; Hands.Throw(it, from, RunRules.Toss(from, aim, Vector3.up, out float t), t); Flung++; _plan = 0; _wait = 0.6f; }
    }
}
