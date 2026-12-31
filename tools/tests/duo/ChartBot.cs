// A captain with the map: stands where they are told, takes what is to be had there, holds it open and hands it over.
using System.Linq;
using Ahoy.AtSea;
using Ahoy.Net;
using UnityEngine;
namespace Ahoy
{
    public sealed partial class Captain
    {
        internal static bool Reading, Spying; /* round and round, while they have the glass up */ internal static float LookYaw => Spying ? Mathf.Repeat(Time.time * 45f, 360f) : 0f;
        /// As CaptainChart.TellChart does it.
        static void TellChart(ref CaptainState s) { s.LookYaw = LookYaw; if (Spying) s.Act = (byte)BodyAct.Spy; if (!Reading) return; byte n = (byte)(ItemCatalog.MapNumber + 1); if (s.Pocket1 == n) s.Pocket1 = 0; if (s.Pocket2 == n) s.Pocket2 = 0; if (s.Pocket3 == n) s.Pocket3 = 0; s.Right = n; s.TwoHanded = true; }
    }

    static class ChartBot
    {
        static LegSea Sea => LegSea.Current; static Captain Me => Captain.Instance;
        static void To(Vector3 l) { Me.transform.rotation = Quaternion.identity; Me.Put(Sea.Island.transform.TransformPoint(l) + Vector3.up * 0.05f); }
        static Vector3 On(float x, float z) => new Vector3(x, Sea.Plan.Shape.Height(x, z), z);
        /// The same on both PCs once the word has come.
        public static string Say()
        {
            var c = Sea?.Chart?.Sheet; if (c == null) return "none"; uint h = 0; for (int i = 0; i < IslandChart.Bytes; i++) h = Hash.Mix(h, c[i]); return $"{c.Count} {h:x} {c.Found} {c.RaftX} {c.RaftZ} {(c.Bark ? "bark" : "cloth")}";
        }
        public static string Offers() => Sea?.Chart == null ? "-" : string.Join(" ", new[] { "charcoal", "bark", "take" }.Where((_, k) => Sea.Chart.Offers(Me, k)));
        public static string Fits() { int n = Sea?.Making == null ? -1 : Sea.Making.Fits(Me, Duo.Me, out _); return n < 0 ? "-" : Crafts.All[n].Id; }
        public static string Sees() { var f = Duo.Friend; return f != null && f.Reads ? "open" : "shut"; }
        public static void Do(string[] a)
        {
            var shape = Sea.Plan.Shape;
            switch (a[1])
            {
                case "tree": foreach (var p in shape.Props) if (p.Name == "isle_old_tree") { float r = IslandShape.Post(p) + 0.8f; for (int k = 0; k < 16; k++) { float t = k * 0.4f, x = p.At.x + Mathf.Sin(t) * r, z = p.At.z + Mathf.Cos(t) * r; if (Mathf.Abs(shape.Height(x, z) - p.At.y) > 1f) continue; To(On(x, z)); return; } } return;
                case "ask": { int what = int.Parse(a[2]); if (Sea.Chart.Offers(Me, what)) Sea.Chart.Press(Me, what); return; }
                // A place some way along the k-th way, 0 .. 100.
                case "way": { var w = shape.Paths[int.Parse(a[2]) % shape.Paths.Count].P; var q = w[Mathf.Clamp(int.Parse(a[3]) * w.Length / 100, 0, w.Length - 1)]; To(On(q.x, q.z)); return; }
                case "top": { var q = shape.Spots.First(o => o.Kind == SpotKind.View).At; To(On(q.x, q.z)); return; }
                case "place": { var q = Sea.Chart.Eye.Places[int.Parse(a[2])].At; To(On(q.x, q.z)); return; }
                case "open": Captain.Reading = a[2] == "1" && Me.Hands.Held.Any(d => d.Id == "map"); return;
                case "spy": Captain.Spying = a[2] == "1"; return;
                // Host: a small fire a step ahead, which burns down in its own time.
                case "fire": { var v = Sea.Leg.Voyage; v.LayFire(Sea.Island.transform.InverseTransformPoint(Me.transform.position + Vector3.forward)); v.Kindle(); v.Tell(ref Sea.State); return; }
                // Holding the two together, as CaptainMake does once Use has been held long enough.
                case "make": { int fits = Sea.Making.Fits(Me, Duo.Me, out _); if (fits >= 0 && Crafts.All[fits].Id == "map") Sea.Ask(LegDeed.Make, fits); return; }
                case "cloth": { var it = ItemSpawner.Live.First(i => i != null && i.Def.Id == "sailcloth"); Sea.Lay(it.Number, Sea.Island.transform.InverseTransformPoint(Me.transform.position + Vector3.forward), 0f); return; }
                case "meet": Me.Put(Duo.Friend.transform.position + new Vector3(0.9f, 0.05f, 0f)); return;
            }
        }
    }
}
