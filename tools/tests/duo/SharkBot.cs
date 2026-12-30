// A captain on the raft when the shark comes: fights it, sleeps, stands at the edge or goes for a swim. What needs the real engine is cut down here too.
using System.Collections.Generic;
using System.Linq;
using Ahoy.AtSea;
using Ahoy.Net;
using UnityEngine;
namespace Ahoy.Audio
{
    public enum SharkPhase { None, Fin, Under, Rush, Hold, Swimmer, Dead }
    public static class Shark { public static int Knocks, Hits; public static SharkPhase Phase; public static void Tell(SharkPhase p, Vector3 at, float k) { Phase = p; if (float.IsNaN(at.x + at.y + at.z + k)) Engine.Errors.Add("the shark is heard from nowhere"); } public static void Bites(Vector3 at, float until) => Knocks++; public static void Struck(bool blade, Vector3 at) => Hits++; public static void Off() { } }
}
namespace Ahoy
{
    public static class SharkWater { public static void Show(in SharkState s, float time, Vector3 at, float heading, float deep) { if (float.IsNaN(at.x + at.y + at.z + heading + deep)) Engine.Errors.Add("the shark is nowhere"); } public static void Clear() { } }
    public sealed partial class Captain
    {
        public static string SharkPlan = ""; public static string Weapon = "oar"; public int Downs, Swung, Landed, Knocked; ItemObject _arm; readonly StrikeClock _blow = new StrikeClock(); int _hitAt = -1, _soon = -1; public static float SwingAt = 0.5f;
        void TellBlow(ref CaptainState s) { if (!_blow.Busy || _blow.Time >= StrikeRules.Seconds) return; s.Act = (byte)BodyAct.Strike; s.ActTime = _blow.Time; s.ActLength = (int)StrikeRules.Kind(Weapon); }
        internal void CancelCargo() { }
        internal void KnockIn(Vector3 away)
        {
            Knocked++; Hands.DropHands(Vector3.zero, true, 0f); if (OnFoot && _motor != null) { _motor.ThrownOff(away + Vector3.up * 3f, 0.7f); return; }
            transform.position += away * 0.8f; _raft = false; Warps++;
        }

        bool Sharking(ref Vector3 p, float dt, out Vector3 go)
        {
            go = default; if (SharkPlan == "") return false; var sea = LegSea.Current; ref var s = ref sea.State.Shark; var raft = Raft.Current.transform; float before = s.BiteAt - sea.State.Time; sea.Row(_raft, false, 0, 0f, 0f);
            var home = raft.TransformPoint(new Vector3(0f, 0f, Duo.Me == 0 ? 0.5f : -0.5f));
            if (SharkPlan == "down") { if (sea.Dark > 0.2f) { Downs++; SharkPlan = "wake"; } else if (_raft) { p = raft.TransformPoint(new Vector3(4f, 0f, 0f)); p.y = -1f; Warps++; } return true; }
            if (SharkPlan == "wake") { if (_raft && _control) SharkPlan = "sleep"; return true; }
            if (SharkPlan == "swim") { if (_raft) { p = raft.TransformPoint(new Vector3(4f, 0f, 0f)); p.y = -1f; Warps++; } if (sea.Hurt.Limping) { SharkPlan = "sleep"; ClimbAboard(); p = transform.position; } return true; }
            if (!_raft) { if ((home - p).magnitude < 2.5f) { ClimbAboard(); p = transform.position; } else go = To(p, home, 4f); return true; }
            if (s.Phase == SharkPhase.Dead) { sea.HaulShark(); return true; }
            var o = SharkRules.Out(s.Edge); var h = ShipLayout.RaftSize * 0.5f; var at = new Vector3(o.x * (h.x - 0.5f), 0f, o.y * (h.y - 0.5f));
            if (s.Comes && SharkPlan != "sleep") p = raft.TransformPoint(at) - Vector3.up * 0.01f; else if (Vector3.Distance(p, home) > 0.3f) p = home;
            // The game's own clock: pressed now, landed 0.15 s later, Presses when the jaws are SwingAt seconds away; if that was too soon it ducks, and they wait for it the next time.
            if (_blow.Tick(dt) && Swing.Struck != null) { bool hit = Swing.Struck(_arm, p, raft.TransformDirection(new Vector3(o.x, 0f, o.y))); _blow.Landed(hit); if (hit) { Landed++; _hitAt = s.Go; _soon = -1; } }
            if (SharkPlan == "fight" && Swing.Here && Swing.Threat != null && Swing.Threat() && before < (_soon > 0 ? Mathf.Min(0.5f, SwingAt) : SwingAt) && _hitAt != s.Go && !s.Low)
            {
                if (_arm == null) { _arm = new GameObject("arm").AddComponent<ItemObject>(); _arm.gameObject.SetActive(false); }
                _arm.Def = ItemCatalog.All.First(d => d.Id == Weapon); if (_blow.Begin(Weapon, true)) { Swung++; _soon = 1; }
            }
            return true;
        }
    }
}
