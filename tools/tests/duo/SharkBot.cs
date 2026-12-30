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
    public static class Swing { public static System.Func<bool> Threat; public static System.Func<ItemObject, Vector3, Vector3, bool> Struck; }
    public sealed partial class Captain
    {
        public static string SharkPlan = ""; public static string Weapon = "oar"; public int Downs, Swung, Landed, Knocked; int _swungAt = -1; ItemObject _arm;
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
            if (SharkPlan == "fight" && Swing.Threat != null && Swing.Threat() && before < 0.35f && _swungAt != s.Go)
            {
                _swungAt = s.Go; Swung++; if (_arm == null) { _arm = new GameObject("arm").AddComponent<ItemObject>(); _arm.gameObject.SetActive(false); }
                _arm.Def = ItemCatalog.All.First(d => d.Id == Weapon); if (Swing.Struck(_arm, p, raft.TransformDirection(new Vector3(o.x, 0f, o.y)))) Landed++;
            }
            return true;
        }
    }
}
