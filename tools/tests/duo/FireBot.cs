// A captain at the fire: stands where they are told and does what Grab would do there, if it would do anything.
using System.Linq;
using Ahoy.AtSea;
using Ahoy.Net;
using UnityEngine;
namespace Ahoy
{
    static class FireBot
    {
        static LegSea Sea => LegSea.Current; static Captain Me => Captain.Instance;
        static void To(Vector3 world) { Me.transform.rotation = Quaternion.identity; Me.Put(world + Vector3.up * 0.05f); }
        static Vector3 World(Vector3 l) => Sea.Island.transform.TransformPoint(l);
        public static string Job() => Sea?.Fire == null ? "-" : Sea.Fire.What(Me) is var j && j == LegFire.Job.None ? $"None raft {LegSea.OnRaft} wet {Me.InWater} at {Sea.Island.transform.InverseTransformPoint(Me.transform.position)} v {Me.Velocity.magnitude:0.0}" : j.ToString();
        /// The same on both PCs once the word has come.
        public static string Say()
        {
            if (Sea == null) return "-"; ref var s = ref Sea.State; var f = s.Fire;
            return $"{f.Laid} {s.FireLit} {s.FireWood} on {string.Join(",", Enumerable.Range(0, 4).Select(i => f.Thing(i) + ":" + (f.FarOn(i) >= 200 ? "burnt" : f.FarOn(i) >= 100 ? "done" : "raw")))} pot {f.Pot} {f.StewIn} {f.Stew} {f.StewFar >= 100} shell {f.Shell:x} {f.Black:x} beds {f.Grows:x} fish {s.Catch:x}";
        }
        public static void Do(string[] a)
        {
            int n = a.Length > 2 && int.TryParse(a[2], out int z) ? z : 0; var fire = Sea.Fire; var shape = Sea.Plan.Shape;
            switch (a[1])
            {
                // A place on the beach, the n-th way round from the landing, where one can be laid a step ahead.
                case "ground":
                    for (int k = 0; k < 400; k++)
                    {
                        float t = Mathf.Atan2(shape.Landing.x, shape.Landing.y) + n * 0.9f + k * 0.03f;
                        for (float r = shape.Extent; r > 4f; r -= 0.5f)
                        {
                            var l = new Vector3(Mathf.Sin(t) * r, 0f, Mathf.Cos(t) * r); l.y = shape.Height(l.x, l.z); if (l.y < 0.9f) continue; if (l.y > 2f) break; if (shape.Blocks(l.x, l.z, 0.5f)) continue;
                            var ahead = Sea.Island.transform.InverseTransformPoint(World(l) + Vector3.forward * 0.95f); if (!FireRules.Fits(shape, ahead) || fire.Is(ahead, 5f)) continue; if (ItemSpawner.Live.Any(i => i != null && !i.Held && !i.Aboard && (i.transform.position - World(l)).magnitude < 3f)) continue; To(World(l)); return;
                        }
                    }
                    return;
                case "near": To(fire.World(new Vector3(Duo.Me == 0 ? 1.1f : -1.1f, 0f, -0.4f))); return;
                case "bed": { int b = 0; foreach (var o in shape.Spots) if (o.Kind == SpotKind.Pools || o.Kind == SpotKind.Oysters) { if (b++ != n) continue; To(World(o.At + new Vector3(0.8f, 0.3f, 0f))); return; } return; }
                case "gather": fire.Gather(n); return;
                case "press": { var j = (LegFire.Job)System.Enum.Parse(typeof(LegFire.Job), a[2]); if (fire.What(Me) == j) fire.Press(Me, j); return; }
                case "rub": if (fire.What(Me) == LegFire.Job.Light) fire.Strike(); return;
                // Host: something fresh into somebody's hands. 0 host, 1 guest.
                case "give": { int s = ItemCatalog.FishSlot(n); if (s >= 0) Sea.Leg.Voyage.Caught(n, s == 5 ? FishKind.Tunny : s > 2 ? FishKind.Snapper : FishKind.Silver); fire.Give(n, int.Parse(a[3])); return; }
                case "food": Sea.Leg.Voyage.Body.Food = n / 100f; if (Sea.Leg.Voyage.Bodies != null) Sea.Leg.Voyage.Bodies.Self(1).Food = n / 100f; return; // both of them
            }
        }
    }
}
