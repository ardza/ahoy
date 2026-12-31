// The raft breaks up wherever she is and whichever way she points, and what is left of her lies before the first island's beach. "SeaTests washed".
using System;
using System.Threading.Tasks;
using Ahoy.AtSea;
using UnityEngine;

static class WashedAshore
{
    public static bool Run(int islands)
    {
        int n = 0, wrong = 0; void Check(bool ok, string what) { n++; if (ok) return; if (wrong++ < 8) Console.WriteLine("FAILED: " + what); }
        foreach (bool bigger in new[] { false, true })
        {
            IslandShape.Bigger = bigger;
            foreach (uint sea in new[] { 0u, LegPlan.GoesOn, LegPlan.GoesOn | LegPlan.Further }) for (uint s = 1; s <= islands; s++)
            {
                var none = new string[0]; var g = Leg.Lead(s * 7919 | sea, none, none, none, LegMore.WashedUp | LegMore.Making); var v = g.Voyage; float way = g.Plan.Way;
                foreach (float far in new[] { 3f, 40f, 90f, 160f, 400f }) for (int turn = 0; turn < 360; turn += 15)
                {
                    string at = $"island {s} of {sea >> 30}{(bigger ? " bigger" : "")}, {turn} degrees off, {far} m out"; v.PutLeg(g.Plan.From + Chart2.Dir(way + turn * 7) * far, way + turn);
                    if (!Task.Run(() => v.WashUp()).Wait(5000)) { Check(false, at + ": it never comes to an end"); return Say(); }
                    v.Tell(ref g.State); float under = g.Plan.Under(g.State.At, g.State.Heading); Check(under < 0.05f && under > -1.2f, $"{at}: {under:0.0} m of water over the sand"); Check((Chart2.Dir(g.State.Heading) - Chart2.Dir(way)).magnitude < 0.02f, at + ": her head to the beach");
                }
            }
        }
        return Say();
        bool Say() { Console.WriteLine($"washed ashore: {n} checked, {wrong} wrong"); return wrong == 0; }
    }
}
