// A captain who mends the raft: stands at the damaged place and does what holding Use would do there, if it would do anything.
using Ahoy.AtSea;
using Ahoy.Net;
using UnityEngine;
namespace Ahoy
{
    static class MendBot
    {
        static LegSea Sea => LegSea.Current; static Captain Me => Captain.Instance;
        /// The same on both PCs once the word has come.
        public static string Say() { if (Sea == null) return "-"; var s = Sea.State.Raft; return $"boards {s.Boards:x} lash {s.Lash:x} knots {s.Knots:x} leak {s.Leak:x} old {s.Old:x} plugs {s.Plugs:x} wrecks {s.Wrecks} mends {s.Mends} at {s.MendAt:x} wear {Sea.State.Wear.Bits:x} frame {Sea.State.Frame.Sort} {Sea.State.Frame.Data:x} {Sea.State.Frame.Tied:x} water {s.Water:0.0}"; }
        public static string Craft() { if (Sea?.Making == null) return "-"; int n = Sea.Making.Fits(Me, Duo.Me, out var at); return n < 0 ? "none" : $"{Crafts.All[n].Id} {Sea.Making.Seconds(n, Me):0.0} {(at - Me.transform.position).magnitude:0.0}"; }
        static Vector3 Up(Vector3 w) { var l = Sea.Island.transform.InverseTransformPoint(w); return new Vector3(w.x, Mathf.Max(Sea.Plan.Shape.Height(l.x, l.z), -0.4f) + 0.05f, w.z); }
        public static void Do(string[] a)
        {
            int N(int i) => int.Parse(a[i]); var t = Sea.Leg.Leads ? Sea.Leg.Voyage.Timbers : null;
            switch (a[1])
            {
                // Host: something is wrong there. log, lash or leak; which; how bad.
                case "hurt": if (a[2] == "log") Sea.Leg.Voyage.WearNow[N(3)] = (WearStage)N(4); else if (a[2] == "lash") t.State.SetLashing(N(3), (LashStage)N(4)); else t.State.SetLeak(N(3), (LeakStage)N(4)); return;
                // Host: where the voyage began, at rest.
                case "afloat": Sea.Leg.Voyage.PutLeg(Vector2.zero, Sea.State.Heading); return;
                // Host: rigged up out of these two. / Mended with everything there is.
                case "rig": { int One(string id) => ItemCatalog.All.FindIndex(d => d.Id == id); Sea.Leg.Voyage.RigsNow.Put((RigKind)N(2), One(a[3]), One(a[4])); foreach (var id in new[] { a[3], a[4] }) { var it = LegMaking.Find(One(id)); if (it != null) Sea.Gone(it); } return; }
                case "patched": t.State.SetBoard(3, Patched.Rough); t.State.SetBoard(7, Patched.Well); t.State.SetKnot(1, Patched.Well); t.State.SetIn(2, Plug.Well); return;
                // Host: that log has been in the water so many seconds. / Onto the log, by its key, with the next one before them.
                case "soak": t.Soak(N(2), N(3)); Sea.Leg.Voyage.TellRaft(); return;
                case "onlog": { if (Raft.Current == null) return; var f = Sea.State.Frame; for (int i = 0; i < f.Timbers; i++) if (f.Key(i) == N(2)) { var p = f.LogMid(i); var r = Raft.Current.transform; Me.transform.rotation = r.rotation; Me.Put(r.TransformPoint(new Vector3(p.x, 0.05f, p.y - 0.3f))); } return; }
                // Host: the pillow in that leak, or out of it.
                case "plug": t.State.SetLeak(N(2), (LeakStage)N(3)); t.State.SetIn(N(2), N(3) == 1 ? Plug.Pillow : Plug.None); return;
                case "water": t.State.Water = N(2) / 100f; return;
                case "whole": t.State = new RaftState { Wrecks = t.State.Wrecks, Mends = t.State.Mends, MendAt = t.State.MendAt }; Sea.Leg.Voyage.WearNow = default; return;
                // Host: this thing, new, into somebody's hands. 0 host, 1 guest.
                case "give": { /* the ship's own thing may be the one that still drifts out there: there is only one of it */ for (int i = 0; i < Sea.State.PieceCount; i++) if (Sea.State.Pieces[i].Kind == LegPlan.FirstItem + N(2)) Sea.Leg.Voyage.Vanish(i); var it = LegMaking.Find(N(2)); if (it != null) Sea.Gone(it); Sea.Making.Give(N(2), N(3)); return; }
                case "stand": { var p = RaftState.At((HurtKind)N(2), N(3)); var in_ = new Vector3(Mathf.Clamp(p.x * 0.55f, -1.4f, 1.4f), 0.05f, Mathf.Clamp(p.y * 0.55f, -1.2f, 1.2f)); var r = Raft.Current.transform; Me.transform.rotation = Quaternion.LookRotation(r.TransformDirection(new Vector3(p.x - in_.x, 0f, p.y - in_.z))); Me.Put(r.TransformPoint(in_)); return; }
                // Where logs can lie, some way round the island from where they are; and then before them.
                case "spot": { var p = Me.transform.position; var from = Sea.Plan.OnChart(p); for (float r = 0f; r < 40f; r += 1f) for (int k = 0; k < 24; k++) if (Sea.Plan.BuildAt(from + Chart2.Dir(k * 15f) * r, out var on, out _)) { Me.Put(Up(Sea.Plan.World(on))); if (Build.CanLay(Sea, Me)) return; /* here it is only offered from a step to one side */ } return; }
                // Beside her as she lies there: so far from the middle, across and along, looking at her.
                case "beside": { var r = Raft.Current; if (r == null) return; float F(int i) => float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture); var at = r.transform.TransformPoint(new Vector3(F(2), 0f, F(3))); var to = r.transform.TransformPoint(new Vector3(F(4), 0f, F(5))) - at; to.y = 0f; Me.transform.rotation = Quaternion.LookRotation(to); Me.Put(Up(at)); return; }
                case "knot": { var f = Sea.State.Frame; if (Raft.Current == null || N(2) >= f.Logs - 1) return; var k = f.KnotAt(N(2), N(3)); float z = N(3) == 0 ? 0.4f : -0.4f; Do(new[] { "mend", "beside", $"{k.x + 0.05f:0.00}", $"{k.y + z:0.00}", $"{k.x:0.00}", $"{k.y:0.00}" }); return; }
                case "aboard": if (Raft.Current != null) Me.ClimbAboard(); return;
                case "push": Me.TryUse_("Push off"); return;
                case "press": { int n = Sea.Making.Fits(Me, Duo.Me, out _); if (n >= 0 && Crafts.All[n].Id == a[2]) Sea.Ask(LegDeed.Make, n); return; }
            }
        }
    }
}
