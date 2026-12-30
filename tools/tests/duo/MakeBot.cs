// A captain who makes things: stands where they are told and holds two things together, if they would fit.
using System.Linq;
using Ahoy.AtSea;
using Ahoy.Net;
using UnityEngine;
namespace Ahoy
{
    static class MakeBot
    {
        static LegSea Sea => LegSea.Current; static Captain Me => Captain.Instance;
        static bool There(ItemObject i, int n) => i != null && i.Number == n && i.gameObject.activeInHierarchy;
        public static string Fit() { if (Sea?.Making == null) return "-"; int k = Sea.Making.Fits(Me, Duo.Me, out _); return k < 0 ? "-" : Crafts.All[k].Id; }
        /// The same on both PCs once the word has come.
        public static string Say() { if (Sea == null) return "-"; var r = Sea.State.Rigs; return $"{r.First:x} {r.Second:x} made " + string.Join(",", Enumerable.Range(0, Crafts.All.Length).Where(i => (Sea.State.Made >> i & 1) == 1).Select(i => Crafts.All[i].Id)); }
        public static string Book() => string.Join(",", Crafts.All.Select(c => c.Id).Where(CraftBook.Knows));
        public static void Do(string[] a)
        {
            switch (a[1])
            {
                case "at": Me.transform.rotation = Raft.Current.transform.rotation; Me.Put(Raft.Current.transform.TransformPoint(new Vector3(float.Parse(a[2]), 0.05f, float.Parse(a[3])))); return;
                case "by": { var i = ItemSpawner.Live.FirstOrDefault(k => There(k, int.Parse(a[2]))); if (i == null) return; Me.transform.rotation = Quaternion.identity; Me.Put(i.transform.position + new Vector3(0f, 0.1f, -0.5f)); return; }
                case "press": { int k = Crafts.Find(a[2]); if (Fit() == a[2]) Sea.Ask(LegDeed.Make, k); return; }
                // What a cheat or a late word would send.
                case "force": Sea.Ask(LegDeed.Make, int.Parse(a[2])); return;
                case "down": Sea.Ask(LegDeed.TakeDown, int.Parse(a[2])); return;
                // Host: this thing into somebody's hands, from wherever it was.
                case "give":
                {
                    int n = int.Parse(a[2]), who = int.Parse(a[3]); var old = ItemSpawner.Live.FirstOrDefault(k => There(k, n)); if (old != null) Sea.Gone(old); var p = LegMaking.Who(who); var it = ItemSpawner.Bring(n, p.Transform.position + Vector3.up, Quaternion.identity, Sea.transform);
                    if (!Duo.Give(n, who)) { Duo.WashUp(n, it.transform.position, it.transform.rotation); return; } if (who == 0) CaptainHands.Own.Receive(it, LegSea.OnRaft); return;
                }
                case "lose": { var i = ItemSpawner.Live.FirstOrDefault(k => There(k, int.Parse(a[2]))); if (i != null) Sea.Gone(i); return; }
                case "stow": { int n = int.Parse(a[2]); var it = ItemSpawner.Bring(n, Raft.Current.transform.position + Vector3.up * 0.6f, Quaternion.identity, Sea.transform); if (it != null && !it.Aboard) { Raft.Current.Take(it); Duo.Haul(n); } return; }
            }
        }
    }
}
