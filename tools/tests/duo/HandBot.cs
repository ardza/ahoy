// A captain ashore who hands Oda things: stands beside her and does what Grab would do there, if it would do anything.
using System.Linq;
using Ahoy.AtSea;
using Ahoy.Net;
using UnityEngine;
namespace Ahoy
{
    static class HandBot
    {
        static LegSea Sea => LegSea.Current; static Captain Me => Captain.Instance;
        static CrewFigure Oda => RunDirector.Current.GetComponentsInChildren<CrewFigure>(true).Concat(Raft.Current.GetComponentsInChildren<CrewFigure>(true)).First(k => k.Mind.Id == "oda");
        static LegThing Prompt => Sea.GetComponentsInChildren<LegThing>(true).FirstOrDefault(t => t.Words == "Hand to Oda" || t.Words == "Take it back");
        static ItemObject Item(int n) => ItemSpawner.Live.FirstOrDefault(i => i != null && i.Number == n && i.gameObject.activeInHierarchy);
        public static void Do(string[] a)
        {
            if (a[1] == "beside") { var p = Oda.transform.position + new Vector3(Duo.Me == 0 ? 1.1f : -1.1f, 0f, 0.2f); p.y = Oda.transform.position.y + 0.05f; Me.transform.position = p; Me.Warps++; return; }
            if (a[1] == "friend") { Me.transform.position = Duo.Friend.transform.position + new Vector3(1.5f, 0.3f, 0f); Me.Warps++; return; }
            // So far from the raft, somewhere one can walk to.
            if (a[1] == "away")
            {
                float want = float.Parse(a[2]); var raft = Raft.Current.transform.position; var best = Vector3.zero; float off = 1e9f; var l = Sea.Plan.Shape;
                for (int x = -80; x <= 80; x++) for (int z = -80; z <= 80; z++) if (Sea.Leg.Shore.Reached(x, z) && l.Height(x, z) > 0.5f && l.Slope(x, z) < 12f) { var q = Sea.Island.transform.TransformPoint(new Vector3(x, l.Height(x, z), z)); float d = Mathf.Abs((q - raft).magnitude - want); if (d < off) { off = d; best = q; } }
                Me.transform.position = best + new Vector3(0f, 0.05f, 0f); Me.Warps++; return;
            }
            if (a[1] == "go") { var t = Prompt; if (t != null && t.CanUse(Me) && (t.PromptPoint - Me.transform.position).magnitude < 3f) t.Use(Me); }
        }
        public static string Ask(string what)
        {
            if (Sea == null || Sea.State.Crew == null) return ""; var m = Sea.State.Crew[1];
            switch (what)
            {
                case "prompt": { var t = Prompt; return t != null && t.CanUse(Me) ? t.Words : "-"; }
                case "arms": return string.Join(" ", Enumerable.Range(0, m.Arms).Select(m.Arm));
                case "crabs": return string.Join(" ", Sea.State.Crabs.Where(c => c.Carries > 0).Select(c => c.Carries - 1));
                // How far the furthest of them is from her, and whether anything else could still push it about.
                case "where": { float far = 0f; string bad = ""; for (int k = 0; k < m.Arms; k++) { var i = Item(m.Arm(k)); if (i == null) { bad += " missing"; continue; } far = Mathf.Max(far, (i.transform.position - Oda.transform.position).magnitude); if (!i.Held || !i.Body.isKinematic) bad += " loose"; } return $"{far:0.00}{bad}"; }
                case "sizes": return string.Join(" ", ItemSpawner.Live.Where(i => i != null && i.Number >= 0 && i.gameObject.activeInHierarchy).OrderBy(i => i.Number).Select(i => i.Number + ":" + i.Def.Size));
                case "gap": { var d = Oda.transform.position - Raft.Current.transform.position; d.y = 0f; return d.magnitude.ToString("R"); }
            }
            return "";
        }
    }
}
