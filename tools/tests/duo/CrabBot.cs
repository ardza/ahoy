// A captain among the crabs: goes away, walks up to one and presses Grab as the game's own prompt has it.
using System.Linq;
using Ahoy.AtSea;
using Ahoy.Net;
using UnityEngine;
namespace Ahoy
{
    static class CrabBot
    {
        static LegSea Sea => LegSea.Current; static Captain Me => Captain.Instance;
        static bool About(LegCrab c) => c.Phase != LegCrabPhase.Buried && c.Phase != LegCrabPhase.Stirring;
        public static string Say() => Sea == null ? "-" : string.Join(" ", Sea.State.Crabs.Select(c => c.Phase + ":" + c.Carries));
        public static string At() => Sea == null ? "" : string.Join(" ", Sea.State.Crabs.Select(c => $"{c.At.x:R} {c.At.y:R}"));
        public static string Gap() { var g = (ShoreGround)typeof(CrabRig).GetField("ground", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(typeof(LegSea).GetField("crabs", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(Sea)); return g == null ? "" : string.Join(" ", Sea.State.Crabs.Select(c => g.RaftGap(Sea.Plan.Island.ToLocal(c.At)).ToString("0.00"))); }
        /// Whoever leads: what they are waiting for.
        public static string Mind() { object Of(object o, string n) => o?.GetType().GetField(n, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(o); var rig = Of(Sea, "crabs"); var m = (LegCrabs)Of(rig, "mind"); return $"rig {rig != null} shore {Sea.Leg.Shore?.Ready} ground {(Of(rig, "ground") as ShoreGround)?.Ready} away {(m == null ? "no mind" : Of(m, "away"))} raids {m?.Raids} {(m == null ? "" : string.Join(" ", m.Captains.Select(c => $"{c.Here} {c.Aboard} {c.At}")))} aground {Sea.State.Aground} at {Sea.Plan.Island.ToLocal(Sea.State.At)}"; }
        static Vector3 World(Vector2 l) => Sea.Island.transform.TransformPoint(new Vector3(l.x, Sea.Plan.Shape.Height(l.x, l.y) + 0.05f, l.y));
        /// Things aboard that they would have.
        public static string Loot() => ItemSpawner.Live.Count(i => i != null && i.Aboard && i.Number >= 0 && CrabRig.Wanted(i.Def)) + "";
        public static void Do(string[] a)
        {
            var places = CrabPlaces.Of(Sea.Plan.Shape); var raft = Sea.Plan.Island.ToLocal(Sea.State.At);
            switch (a[1])
            {
                // Well away from the raft, and out of the way of the crabs and their heap.
                case "far": { Vector2 best = default; float most = -1f; for (int x = -40; x <= 40; x += 4) for (int z = -40; z <= 40; z += 4) { var p = new Vector2(x, z); if (!(_shore ??= new LegShore(Sea.Plan, null).Finish()).Reached(x, z)) continue; float d = Mathf.Min(Chart2.Dist(p, raft) - 14f, Chart2.Dist(p, places.Heap) - 5f); foreach (var h in places.Homes) d = Mathf.Min(d, Chart2.Dist(p, h) - 8f); if (d > most) { most = d; best = p; } } Me.Put(World(best + new Vector2(Duo.Me, 0f))); return; }
                case "heap": Me.Put(World(places.Heap + new Vector2(2.6f, Duo.Me))); return;
                // Behind one of them, with something or without, as it is seen here; and Grab. Or before its claws.
                case "grab": case "front":
                    for (int i = 0; i < 3; i++)
                    {
                        var c = Sea.State.Crabs[i]; if (!About(c) || c.Carries > 0 != (a[2] == "laden")) continue; if (a.Length > 3 && i != int.Parse(a[3])) continue;
                        var at = Sea.Plan.Island.ToLocal(c.At) - Chart2.Dir(c.Heading - Sea.Plan.Island.Facing) * (a[1] == "front" ? -0.9f : 0.9f); Me.Put(World(at));
                        var prompt = Sea.GetComponentsInChildren<LegThing>().Where(t => (t.Prompt == "Catch it" || t.Prompt == "Get it back" || t.Prompt == "Shoo it off") && t.CanUse(Me)).OrderBy(t => (t.PromptPoint - Me.transform.position).sqrMagnitude).FirstOrDefault();
                        if (prompt != null && (prompt.PromptPoint - Me.transform.position).magnitude < prompt.Reach + 0.4f) { Me.Used++; prompt.Use(Me); Grabbed = prompt.Prompt; } return;
                    }
                    return;
            }
        }
        public static string Grabbed = "-"; static LegShore _shore;
    }
}
